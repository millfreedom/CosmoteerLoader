using System;
using System.Collections.Generic;
using Halfling.Application;
using Halfling.Audio;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;
using Halfling.Gui.Components.ToolTips;
using Halfling.Input;
using Halfling.Windows;

namespace Halfling.Gui;

/// <summary>
/// The root object that manages and renders a tree of GUI widgets.
/// </summary>
public class GuiRoot : GuiRoot<SimpleBox>
{
	/// <summary>
	/// Gets or sets the global UI scale used by all GuiRoot objects that do not themselves
	/// override this global setting via the OverrideUIScale property.
	/// </summary>
	public static float GlobalUIScale
	{
		get;
		set
		{
			if (value <= 0f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			if (!value.Equals(field))
			{
				float old = field;
				field = value;
				GlobalUIScaleChanged?.Invoke(null, new ValueChangedEventArgs<float>(old, value));
			}
		}
	} = 1f;

	/// <summary>
	/// Gets or sets the audio group to use for GuiRoots that don't specify their own DefaultAudioGroup.
	/// If null, then the AudioManager.DefaultAudioGroup will be used.
	/// </summary>
	public static AudioGroup? GlobalDefaultAudioGroup { get; set; }

	/// <summary>
	/// Gets or sets the widget at the root of the GUI.
	/// </summary>
	public new SimpleBox RootWidget => base.RootWidget ?? throw new InvalidOperationException("No RootWidget set.");

	/// <summary>
	/// Invoked when the global UI scale has changed.
	/// </summary>
	public static event EventHandler<ValueChangedEventArgs<float>>? GlobalUIScaleChanged;

	/// <summary>
	/// Creates a new GuiRoot.
	/// </summary>
	/// <param name="customBoundsProvider">
	/// If not null, the IRectProvider which will provide the un-scaled pixel rect boundaries in which the GUI will be located.
	/// If null, then the application window's boundaries will be used, as determined by a FullWindowRectProvider.
	/// </param>
	/// <param name="initSimpleBox">If true, initializes the RootWidget object with a SimpleBox whose nine-slice is deactivated</param>
	public GuiRoot(IRectProvider? customBoundsProvider = null, bool initSimpleBox = true)
		: base(customBoundsProvider)
	{
		if (initSimpleBox)
		{
			base.RootWidget = new SimpleBox(null);
			base.RootWidget.AnchorRect = AnchorPresets.Fill;
			base.RootWidget.NineSlice.SelfActive = false;
			base.RootWidget.NineSlice.Flags = NineSliceFlags.None;
			base.RootWidget.NineSlice.Borders = new Borders(0f);
			base.RootWidget.InputBlockMode = InputBlockMode.Auto;
		}
	}

	/// <summary>
	/// Adds the specified child to the root.
	/// This is a simple shortcut method for RootWidget.AddChild.
	/// For more advanced adding, removing, and ordering of children, use the RootWidget.Children collection.
	/// </summary>
	public void AddChild(Widget child)
	{
		RootWidget.AddChild(child);
	}
}
/// <summary>
/// The root object that manages and renders a tree of GUI widgets.
/// </summary>
public class GuiRoot<TRoot> : AppStateEx, IGuiRoot, IWidgetParent, IFrameEvents, IChildRaiseable, WidgetClickController.ISimultaneousClickPreventer where TRoot : class, IChildWidget
{
	/// <summary>
	/// Wraps a callback with its call order.
	/// </summary>
	private readonly struct CallbackWrapper<T>(T callback, int callOrder) : IComparable<CallbackWrapper<T>>
	{
		public readonly T Callback = callback;

		public readonly int CallOrder = callOrder;

		public int CompareTo(CallbackWrapper<T> other)
		{
			return CallOrder.CompareTo(other.CallOrder);
		}
	}

	private readonly ScaledRectProvider _scaledRectProvider;

	private readonly SimpleWidgetStatus _widgetStatus = new SimpleWidgetStatus(selfActive: true, selfInputActive: true, null);

	private readonly RenderTreeRoot _renderTree = new RenderTreeRoot();

	private readonly MinQueue<CallbackWrapper<GuiRootCallback>> _preDrawCallbacks = new MinQueue<CallbackWrapper<GuiRootCallback>>();

	private readonly MinQueue<CallbackWrapper<GuiRootCallback>> _preInputCallbacks = new MinQueue<CallbackWrapper<GuiRootCallback>>();

	private readonly MinQueue<CallbackWrapper<GuiRootCallback>> _preInputOrDrawCallbacks = new MinQueue<CallbackWrapper<GuiRootCallback>>();

	private readonly List<IChildWidget> _dropTargets = new List<IChildWidget>();

	private readonly List<IChildWidget> _dropTargetsCopy = new List<IChildWidget>();

	private bool _isActivated;

	private bool _alreadyClickedThisFrame;

	private EventHandler<EventArgs>? e_beforeDrawDescendants;

	private EventHandler<EventArgs>? e_afterDrawDescendants;

	private EventHandler<EventArgs>? e_beforeInputDescendants;

	private EventHandler<EventArgs>? e_afterInputDescendants;

	private EventHandler<EventArgs>? e_outputRetrievable;

	private bool p_overrideUIScale;

	/// <summary>
	/// Gets or sets the IRectProvider that provides the un-scaled pixel rect boundaries in which the GUI will be located.
	/// </summary>
	public IRectProvider? BoundsProvider
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != field)
			{
				field = value;
				_scaledRectProvider.RectProvider = field;
			}
		}
	}

	/// <summary>
	/// Gets the IRectProvider that provides the rect boundaries in which the GUI will be located after being scaled by the UIScale.
	/// </summary>
	public IRectProvider ScaledBoundsProvider => _scaledRectProvider;

	/// <summary>
	/// Gets or sets the widget at the root of the GUI.
	/// </summary>
	public TRoot? RootWidget
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null)
				{
					_renderTree.Remove(field.GetRenderNode());
					field.UnsetParent();
					field.SetRootRecursive(null);
				}
				field = value;
				if (field != null)
				{
					_renderTree.Insert(0, field.GetRenderNode());
					field.SetRootRecursive(this);
					field.SetParent(this);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the screen will be automatically cleared before the GUI is rendered.
	/// The default is true.
	/// </summary>
	public bool AutoClear { get; set; }

	/// <summary>
	/// Gets whether any widget reacted to user input during the previous input operation.
	/// </summary>
	public bool Reacted { get; private set; }

	/// <summary>
	/// Gets the mouse location in UI scaled space as of the last call to Input().
	/// </summary>
	public Vector2 UIMouseLocation { get; private set; }

	/// <summary>
	/// Gets the cursor that should be be displayed to the user, or null if the default cursor should be displayed.
	/// If this GuiRoot is the top app state, the current window cursor will be automatically set to match this property at the end of every frame.
	/// </summary>
	public Cursor? Cursor
	{
		get
		{
			return GetStateCursor();
		}
		protected set
		{
			SetStateCursor(value);
		}
	}

	/// <summary>
	/// Gets or sets the cursor that should be displayed to the user, or null to display the default cursor.
	/// </summary>
	Cursor? IGuiRoot.Cursor
	{
		get
		{
			return Cursor;
		}
		set
		{
			Cursor = value;
		}
	}

	/// <summary>
	/// Gets or sets the input axis used to determine the mouse location.
	/// </summary>
	public IInput2Axis<int> MouseLocationInputAxis { get; set; } = App.Mouse.Location;

	/// <summary>
	/// Gets or sets whether and to what value the UI scale specified in the static GlobalUIScale property should be overridden.
	/// If null, it will not be overridden and the UI scale will be the same value as the static GlobalUIScale property.
	/// </summary>
	public float? OverrideUIScale
	{
		get
		{
			if (p_overrideUIScale)
			{
				return UIScale;
			}
			return null;
		}
		set
		{
			if (value.HasValue)
			{
				p_overrideUIScale = true;
				UIScale = value.Value;
			}
			else
			{
				p_overrideUIScale = false;
				UIScale = GuiRoot.GlobalUIScale;
			}
		}
	}

	/// <summary>
	/// Gets the number of pixels occupied by a single UI-relative distance unit.
	/// This will be equal to OverrideUIScale if that is not null, otherwise it will
	/// be equal to the static GlobalUIScale property.
	/// </summary>
	/// <remarks>
	/// For example, a value of 1 means that 1 UI unit is equal to 1 pixel. A value of
	/// 2 means that 1 UI unit is equal to 2 pixels. A value of 0.5 means that 2 UI units
	/// are equal to 1 pixel.
	/// </remarks>
	public float UIScale
	{
		get;
		private set
		{
			if (value <= 0f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			if (value.Equals(field))
			{
				return;
			}
			float old = field;
			field = value;
			InverseUIScale = 1f / value;
			UIToPixelMatrix = Matrix.Scaling(value, value);
			PixelToUIMatrix = Matrix.Scaling(1f / value, 1f / value);
			_scaledRectProvider.Scale = new Vector2(InverseUIScale, InverseUIScale);
			RootWidget?.OnUIScaleChanged(value);
			foreach (IChildWidget dropTarget in _dropTargets)
			{
				dropTarget.OnUIScaleChanged(value);
			}
			UIScaleChanged?.Invoke(null, new ValueChangedEventArgs<float>(old, value));
		}
	} = 1f;

	/// <summary>
	/// Gets the number of UI-relative distance units occupied by a single pixel.
	/// For example, a value of 1 means that 1 UI unit is equal to 1 pixel. A value of
	/// 2 means that 2 UI units are equal to 1 pixel. A value of 0.5 means that 1 UI unit
	/// is equal to 2 pixels.
	/// </summary>
	public float InverseUIScale
	{
		get;
		private set
		{
			field = value;
		}
	} = 1f;

	/// <summary>
	/// Gets a Matrix that scales from UI to pixel coordinates.
	/// </summary>
	public Matrix UIToPixelMatrix
	{
		get;
		private set
		{
			field = value;
		}
	} = Matrix.Identity;

	/// <summary>
	/// Gets a Matrix that scales from pixel coordinates to UI coordinates.
	/// </summary>
	public Matrix PixelToUIMatrix
	{
		get;
		private set
		{
			field = value;
		}
	} = Matrix.Identity;

	/// <summary>
	/// Gets the tool tip display object to use by default for displaying a tool tip when the child doesn't override it.
	/// </summary>
	public IToolTipDisplay? ToolTipDisplay { get; set; }

	/// <summary>
	/// Gets or sets the default audio group to use when playing UI sounds for widgets of this GuiRoot that don't
	/// specify their own audio group. If null, then GuiRoot.GlobalDefaultAudioGroup will be used.
	/// </summary>
	public AudioGroup? DefaultAudioGroup { get; set; }

	/// <summary>
	/// Gets or sets the IInputFilter object that will be used while this root is the top-level application state.
	/// </summary>
	public IInputFilter? InputFilter
	{
		get;
		set
		{
			if (value != field)
			{
				if (_isActivated)
				{
					App.Input.InputFilter = value;
				}
				field = value;
			}
		}
	}

	/// <summary>
	/// Gets the widget at the root of the GUI.
	/// </summary>
	IChildWidget? IGuiRoot.RootWidget => RootWidget;

	/// <summary>
	/// Gets the IRectProvider that provides the rect of this parent.
	/// </summary>
	IRectProvider IWidgetParent.RectProvider => _scaledRectProvider;

	/// <summary>
	/// Gets the IWidgetStatus that provides the status of this parent.
	/// </summary>
	IWidgetStatus IWidgetParent.WidgetStatus => _widgetStatus;

	/// <summary>
	/// Gets the IFrameEvents that provides per-frame events from this parent.
	/// </summary>
	IFrameEvents IWidgetParent.FrameEvents => this;

	/// <summary>
	/// Gets the Widget to which this IWidgetParent object is attached, if any.
	/// </summary>
	Widget? IWidgetParent.Widget => null;

	/// <summary>
	/// Gets or sets whether a widget was already clicked this frame.
	/// Will be cleared at the end of every input operation.
	/// </summary>
	bool WidgetClickController.ISimultaneousClickPreventer.AlreadyClickedThisFrame
	{
		get
		{
			return _alreadyClickedThisFrame;
		}
		set
		{
			_alreadyClickedThisFrame = value;
		}
	}

	/// <summary>
	/// Invoked when the global UI scale has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? UIScaleChanged;

	/// <summary>
	/// Invoked immediately before the entire GUI is drawn to the screen.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeFrameDraw;

	/// <summary>
	/// Invoked immediately after the BeforeFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameDrawDescendants
	{
		add
		{
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeDrawDescendants, value);
		}
		remove
		{
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeDrawDescendants, value);
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI is drawn to the screen.
	/// </summary>
	public event EventHandler<EventArgs>? AfterFrameDraw;

	/// <summary>
	/// Invoked immediately after the AfterFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameDrawDescendants
	{
		add
		{
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterDrawDescendants, value);
		}
		remove
		{
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterDrawDescendants, value);
		}
	}

	/// <summary>
	/// Invoked immediately before the entire GUI handles user input.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeFrameInput;

	/// <summary>
	/// Invoked immediately after the BeforeFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameInputDescendants
	{
		add
		{
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeInputDescendants, value);
		}
		remove
		{
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeInputDescendants, value);
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI handles user input.
	/// </summary>
	public event EventHandler<EventArgs>? AfterFrameInput;

	/// <summary>
	/// Invoked immediately after the AfterFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameInputDescendants
	{
		add
		{
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterInputDescendants, value);
		}
		remove
		{
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterInputDescendants, value);
		}
	}

	/// <summary>
	/// Invoked when the user input has been processed and the output from the GUI is retrievable.
	/// Primarily used by the quick-mode GUI during the Output phase.
	/// </summary>
	event EventHandler<EventArgs>? IGuiRoot.OutputRetrievable
	{
		add
		{
			e_outputRetrievable = (EventHandler<EventArgs>)Delegate.Combine(e_outputRetrievable, value);
		}
		remove
		{
			e_outputRetrievable = (EventHandler<EventArgs>)Delegate.Remove(e_outputRetrievable, value);
		}
	}

	/// <summary>
	/// Invoked when the user has started a drag-and-drop operation.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? DragAndDropStarted;

	/// <summary>
	/// Invoked when the user has moved the mouse cursor during a drag-and-drop operation.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? DragAndDropMoved;

	/// <summary>
	/// Invoked when the user has successfully drag-and-dropped onto another widget.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? DragAndDropCompleted;

	/// <summary>
	/// Invoked when the user has canceled a drag-and-drop operation without actually dropping onto another widget.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? DragAndDropCanceled;

	/// <summary>
	/// Invoked when a drag-and-drop operation has ended, regardless of whether it was completed or canceled.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? DragAndDropEnded;

	/// <summary>
	/// Creates a new GuiRoot.
	/// </summary>
	/// <param name="customBoundsProvider">
	/// If not null, the IRectProvider which will provide the un-scaled pixel rect boundaries in which the GUI will be located.
	/// If null, then the application window's boundaries will be used, as determined by a FullWindowRectProvider.
	/// </param>
	public GuiRoot(IRectProvider? customBoundsProvider = null)
	{
		if (customBoundsProvider == null)
		{
			customBoundsProvider = App.Window;
		}
		_scaledRectProvider = new ScaledRectProvider(customBoundsProvider, new Vector2(1f / GuiRoot.GlobalUIScale, 1f / GuiRoot.GlobalUIScale));
		BoundsProvider = customBoundsProvider;
		UIScale = GuiRoot.GlobalUIScale;
		AutoClear = true;
		_renderTree.Name = GetType().Name;
		WeakEventHandler.SubscribeStatic<ValueChangedEventArgs<float>>(typeof(GuiRoot), "GlobalUIScaleChanged", OnGlobalUIScaleChanged);
	}

	/// <summary>
	/// Before the next draw operation, calls the specified callback delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	public void AddOneTimePreDrawCallback(GuiRootCallback callback, int callOrder = 0)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preDrawCallbacks.Enqueue(new CallbackWrapper<GuiRootCallback>(callback, callOrder));
	}

	/// <summary>
	/// Before the next input operation, calls the specified delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	public void AddOneTimePreInputCallback(GuiRootCallback callback, int callOrder = 0)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preInputCallbacks.Enqueue(new CallbackWrapper<GuiRootCallback>(callback, callOrder));
	}

	/// <summary>
	/// Before the next input or draw operation, whichever comes first, calls the specified delegate.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	public void AddOneTimePreInputOrDrawCallback(GuiRootCallback callback, int callOrder = 0)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preInputOrDrawCallbacks.Enqueue(new CallbackWrapper<GuiRootCallback>(callback, callOrder));
	}

	/// <summary>
	/// Draws the GUI to the screen.
	/// </summary>
	public virtual void Draw()
	{
		if (AutoClear)
		{
			App.Graphics.Clear();
		}
		using (App.Graphics.PushTransform())
		{
			App.Graphics.Transform = Matrix.ProjectionOrthographic(App.Graphics);
			_renderTree.Transform = UIToPixelMatrix;
			BeforeFrameDraw?.Invoke(this, EventArgs.Empty);
			e_beforeDrawDescendants?.Invoke(this, EventArgs.Empty);
			ProcessCallbacks(_preDrawCallbacks, _preInputOrDrawCallbacks);
			_renderTree.Draw(App.Graphics);
			AfterFrameDraw?.Invoke(this, EventArgs.Empty);
			e_afterDrawDescendants?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public virtual void Input()
	{
		Cursor = null;
		UIMouseLocation = TransformToUI(new Vector2(MouseLocationInputAxis.X.Value, MouseLocationInputAxis.Y.Value));
		BeforeFrameInput?.Invoke(this, EventArgs.Empty);
		e_beforeInputDescendants?.Invoke(this, EventArgs.Empty);
		ProcessCallbacks(_preInputCallbacks, _preInputOrDrawCallbacks);
		bool reacted = false;
		foreach (IChildWidget w in _dropTargets)
		{
			_dropTargetsCopy.Add(w);
		}
		for (int i = _dropTargetsCopy.Count - 1; i >= 0; i--)
		{
			reacted = _dropTargetsCopy[i].OnMouseInParent(reacted) | reacted;
		}
		_dropTargetsCopy.Clear();
		if (RootWidget != null)
		{
			reacted = RootWidget.OnMouseInParent(reacted) | reacted;
		}
		Reacted = reacted;
		AfterFrameInput?.Invoke(this, EventArgs.Empty);
		e_afterInputDescendants?.Invoke(this, EventArgs.Empty);
		_alreadyClickedThisFrame = false;
		e_outputRetrievable?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Should be called if the UI is "activated" such that it can be interacted with by the player.
	/// If this GuiRoot it being used as a full app state, then there is no need to manually call this; activation will be handled automatically.
	/// </summary>
	public void OnActivated()
	{
		_isActivated = true;
		if (InputFilter != null)
		{
			App.Input.InputFilter = InputFilter;
		}
	}

	/// <summary>
	/// Should be called if the UI is "deactivated" such that it temporarily cannot be interacted with by the player.
	/// If this GuiRoot it being used as a full app state, then there is no need to call manually this; deactivation will be handled automatically.
	/// </summary>
	public void OnDeactivated()
	{
		_isActivated = false;
		if (InputFilter != null)
		{
			App.Input.InputFilter = null;
		}
		foreach (IChildWidget w in _dropTargets)
		{
			_dropTargetsCopy.Add(w);
		}
		for (int i = _dropTargetsCopy.Count - 1; i >= 0; i--)
		{
			_dropTargetsCopy[i].OnMouseInParent(alreadyReacted: true);
		}
		_dropTargetsCopy.Clear();
		if (RootWidget != null)
		{
			RootWidget.OnMouseInParent(alreadyReacted: true);
		}
		Reacted = false;
	}

	/// <summary>
	/// Adds the specified drop target to the list of Widgets to be rendered over the root node.
	/// </summary>
	public void AddDropTarget(IChildWidget dropTarget)
	{
		if (dropTarget == null)
		{
			throw new ArgumentNullException("dropTarget");
		}
		if (_dropTargets.Contains(dropTarget))
		{
			throw new InvalidOperationException("The specified drop target was already added to the GuiRoot.");
		}
		_renderTree.Add(dropTarget.GetRenderNode());
		dropTarget.SetRootRecursive(this);
		dropTarget.SetParent(this);
		_dropTargets.Add(dropTarget);
	}

	/// <summary>
	/// Removes the specified drop target from the list of Widgets to be rendered over the root node.
	/// </summary>
	/// <returns>Whether the specified drop target existed in the list of drop targets and was removed.</returns>
	public bool RemoveDropTarget(IChildWidget dropTarget)
	{
		if (dropTarget == null)
		{
			throw new ArgumentNullException("dropTarget");
		}
		if (_dropTargets.Remove(dropTarget))
		{
			_renderTree.Remove(dropTarget.GetRenderNode());
			dropTarget.UnsetParent();
			dropTarget.SetRootRecursive(null);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Transforms the specified coordinate from UI space to pixel space.
	/// </summary>
	public float TransformToPixels(float ui)
	{
		return ui * UIScale;
	}

	/// <summary>
	/// Transforms the specified vector from UI space to pixel space.
	/// </summary>
	public Vector2 TransformToPixels(Vector2 uiVector)
	{
		return uiVector * UIScale;
	}

	/// <summary>
	/// Transforms the specified vector from UI space to pixel space.
	/// </summary>
	public Vector3 TransformToPixels(Vector3 uiVector)
	{
		return new Vector3(uiVector.X * UIScale, uiVector.Y * UIScale, uiVector.Z);
	}

	/// <summary>
	/// Transforms the specified rect from UI space to pixel space.
	/// </summary>
	public Rect TransformToPixels(Rect uiRect)
	{
		return new Rect(uiRect.X * UIScale, uiRect.Y * UIScale, uiRect.Width * UIScale, uiRect.Height * UIScale);
	}

	/// <summary>
	/// Transforms the specified quad from UI space to pixel space.
	/// </summary>
	public Quad TransformToPixels(Quad uiQuad)
	{
		uiQuad.V1.Location = TransformToPixels(uiQuad.V1.Location);
		uiQuad.V2.Location = TransformToPixels(uiQuad.V2.Location);
		uiQuad.V3.Location = TransformToPixels(uiQuad.V3.Location);
		uiQuad.V4.Location = TransformToPixels(uiQuad.V4.Location);
		return uiQuad;
	}

	/// <summary>
	/// Transforms the specified coordinate from pixel space to UI space.
	/// </summary>
	public float TransformToUI(float pixel)
	{
		return pixel * InverseUIScale;
	}

	/// <summary>
	/// Transforms the specified vector from pixel space to UI space.
	/// </summary>
	public Vector2 TransformToUI(Vector2 pixelVector)
	{
		return pixelVector * InverseUIScale;
	}

	/// <summary>
	/// Transforms the specified vector from pixel space to UI space.
	/// </summary>
	public Vector3 TransformToUI(Vector3 pixelVector)
	{
		return new Vector3(pixelVector.X * InverseUIScale, pixelVector.Y * InverseUIScale, pixelVector.Z);
	}

	/// <summary>
	/// Transforms the specified rect from pixel space to UI space.
	/// </summary>
	public Rect TransformToUI(Rect pixelRect)
	{
		return new Rect(pixelRect.X * InverseUIScale, pixelRect.Y * InverseUIScale, pixelRect.Width * InverseUIScale, pixelRect.Height * InverseUIScale);
	}

	/// <summary>
	/// Transforms the specified quad from pixel space to UI space.
	/// </summary>
	public Quad TransformToUI(Quad pixelQuad)
	{
		pixelQuad.V1.Location = TransformToUI(pixelQuad.V1.Location);
		pixelQuad.V2.Location = TransformToUI(pixelQuad.V2.Location);
		pixelQuad.V3.Location = TransformToUI(pixelQuad.V3.Location);
		pixelQuad.V4.Location = TransformToUI(pixelQuad.V4.Location);
		return pixelQuad;
	}

	/// <summary>
	/// Returns all of the widgets underneath the specified UI-relative point.
	/// </summary>
	/// <param name="inputActiveOnly">If true, only those widgets that are input-active will be returned.</param>
	/// <param name="frontOccludesBack">If true, widgets will block other widgets underneath from being returned.</param>
	/// <param name="condition">If not null, only those widgets satisfying this condition will be returned.</param>
	public IEnumerable<Widget> GetWidgetsUnderPoint(Vector2 uiPoint, bool inputActiveOnly = false, bool frontOccludesBack = false, Predicate<Widget>? condition = null)
	{
		int i = _dropTargets.Count - 1;
		while (true)
		{
			if (i >= 0)
			{
				IChildWidget childWidget = _dropTargets[i];
				if (childWidget is Widget child)
				{
					foreach (Widget item in child.GetWidgetsUnderPoint(uiPoint, inputActiveOnly, frontOccludesBack, condition))
					{
						yield return item;
					}
					if (frontOccludesBack && child.IsActive && child.ScreenRect.Contains(in uiPoint))
					{
						break;
					}
				}
				i--;
				continue;
			}
			if (!(RootWidget is Widget w))
			{
				break;
			}
			foreach (Widget item2 in w.GetWidgetsUnderPoint(uiPoint, inputActiveOnly, frontOccludesBack, condition))
			{
				yield return item2;
			}
			break;
		}
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	bool IWidgetParent.SuppressChildAutoWidth(Widget widget)
	{
		return false;
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	bool IWidgetParent.SuppressChildAutoHeight(Widget widget)
	{
		return false;
	}

	/// <summary>
	/// Raises the specified child to the front of this list so that it
	/// handles user input first and is rendered on top of the other children.
	/// </summary>
	void IChildRaiseable.RaiseToFront(IChildWidget child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		int index = _dropTargets.IndexOf(child);
		if (index >= 0)
		{
			_renderTree.Remove(child.GetRenderNode());
			_dropTargets.Remove(child);
			_renderTree.Add(child.GetRenderNode());
			_dropTargets.Add(child);
		}
	}

	/// <summary>
	/// Should be called when the user has started a drag-and-drop operation.
	/// </summary>
	void IGuiRoot.OnDragAndDropStarted(Widget source, Widget? target, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		DragAndDropStarted?.Invoke(this, new DragAndDropEventArgs(source, target, data));
	}

	/// <summary>
	/// Should be called when the user has moved the mouse cursor during a drag-and-drop operation.
	/// </summary>
	void IGuiRoot.OnDragAndDropMoved(Widget source, Widget? target, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		DragAndDropMoved?.Invoke(this, new DragAndDropEventArgs(source, target, data));
	}

	/// <summary>
	/// Should be called when the user has successfully drag-and-dropped onto another widget.
	/// </summary>
	void IGuiRoot.OnDragAndDropCompleted(Widget source, Widget target, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		DragAndDropCompleted?.Invoke(this, new DragAndDropEventArgs(source, target, data));
	}

	/// <summary>
	/// Should be called when the user has canceled a drag-and-drop operation without actually dropping onto another widget.
	/// </summary>
	void IGuiRoot.OnDragAndDropCanceled(Widget source, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		DragAndDropCanceled?.Invoke(this, new DragAndDropEventArgs(source, null, data));
	}

	/// <summary>
	/// Should be called when a drag-and-drop operation has ended, regardless of whether it was completed or canceled.
	/// </summary>
	void IGuiRoot.OnDragAndDropEnded(Widget source, Widget? target, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		DragAndDropEnded?.Invoke(this, new DragAndDropEventArgs(source, target, data));
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		OnActivated();
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void DeactivatedDelayed()
	{
		OnDeactivated();
	}

	/// <summary>
	/// Called when the global UI scale has changed.
	/// </summary>
	private void OnGlobalUIScaleChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		if (!OverrideUIScale.HasValue)
		{
			UIScale = GuiRoot.GlobalUIScale;
		}
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action drawParent)
	{
		Draw();
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected override void Input(Action inputParent)
	{
		Input();
	}

	/// <summary>
	/// Processes callbacks in priority order from the specified two queues.
	/// </summary>
	private void ProcessCallbacks(MinQueue<CallbackWrapper<GuiRootCallback>> queue1, MinQueue<CallbackWrapper<GuiRootCallback>> queue2)
	{
		while (queue1.Count > 0 || queue2.Count > 0)
		{
			if (queue1.Count > 0 && (queue2.Count == 0 || queue1.Peek().CallOrder <= queue2.Peek().CallOrder))
			{
				queue1.Dequeue().Callback(this);
			}
			else
			{
				queue2.Dequeue().Callback(this);
			}
		}
	}
}
