using System;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.DragAndDrop;

/// <summary>
/// Allows the attached widget to be "drag-and-dropped" onto another widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDragAndDropSource : WidgetComponent, IDragAndDropStateProvider
{
	private bool _isPreDragging;

	private Vector2 _dragCursorStartLoc;

	private Vector2 _dragCursorPrevLoc;

	private Color _originalColorScale;

	/// <summary>
	/// Gets whether a drag-and-drop operation is currently in-progress.
	/// </summary>
	public bool IsDragging { get; private set; }

	/// <summary>
	/// Gets the current DragAndDropState.
	/// </summary>
	public DragAndDropState DragAndDropState
	{
		get;
		private set
		{
			if (value != field)
			{
				DragAndDropState old = field;
				field = value;
				DragAndDropStateChanged?.Invoke(this, new ValueChangedEventArgs<DragAndDropState>(old, value));
			}
		}
	} = DragAndDropState.None;

	/// <summary>
	/// Gets or sets the mouse IInputButton which is used to drag-and-drop.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton MouseButton
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (IsActive)
			{
				Widget.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
			field = value;
			if (IsActive)
			{
				Widget.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Gets or sets the distance that the mouse cursor must be dragged before an actual drag-and-drop operation is started.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float DragThreshold { get; set; } = 8f;

	/// <summary>
	/// Gets or sets the data attached to the drag-and-drop operation.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public object? Data { get; set; }

	/// <summary>
	/// Gets or sets the widget that is displayed near the mouse cursor during a drag-and-drop operation.
	/// </summary>
	public Widget? DragWidget { get; set; }

	/// <summary>
	/// Gets or sets the color scale of the attached widget that will be applied while it is being dragged.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color ColorScaleWhileDragging { get; set; } = Color.White;

	/// <summary>
	/// Gets or sets the sound effect, if any, to play when a drag-and-drop operation successfully completes on this target.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? DropSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the DropSound will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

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
	/// Invoked when the DragAndDropState property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<DragAndDropState>>? DragAndDropStateChanged;

	/// <summary>
	/// Creates a new WidgetDragAndDropSource.
	/// </summary>
	/// <param name="data">The data attached to the drag-and-drop operation.</param>
	public WidgetDragAndDropSource(object? data = null)
	{
		Data = data;
	}

	/// <summary>
	/// Copies settings from the specified WidgetDragAndDropSource.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetDragAndDropSource other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
		Data = other.Data;
		ColorScaleWhileDragging = other.ColorScaleWhileDragging;
		DropSound = other.DropSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
		Widget.InputDeactivated += OnWidgetInputDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		EndDrag();
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
		Widget.InputDeactivated -= OnWidgetInputDeactivated;
	}

	/// <summary>
	/// Called when the widget's input is disabled.
	/// </summary>
	private void OnWidgetInputDeactivated(object? sender, EventArgs e)
	{
		EndDrag();
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (Widget.IsInputActive)
		{
			StartPreDrag();
		}
	}

	/// <summary>
	/// Should be called to start dragging before the drag-and-drop threshold is met.
	/// </summary>
	private void StartPreDrag()
	{
		if (!_isPreDragging && !IsDragging)
		{
			Widget.BeforeFrameInput += ContinueDrag;
			_dragCursorStartLoc = Root.UIMouseLocation;
			_isPreDragging = true;
		}
	}

	/// <summary>
	/// Should be called to continue dragging the object.
	/// </summary>
	private void ContinueDrag(object? sender, EventArgs eventArgs)
	{
		if (MouseButton.IsDown && IsActive)
		{
			if (_isPreDragging)
			{
				float dist = (Root.UIMouseLocation - _dragCursorStartLoc).Length;
				if (dist >= DragThreshold)
				{
					_isPreDragging = false;
					IsDragging = true;
					Widget targetWidget = GetTarget()?.Widget;
					DragAndDropState = ((targetWidget != null) ? DragAndDropState.Hovering : DragAndDropState.Dragging);
					DragAndDropStarted?.Invoke(this, new DragAndDropEventArgs(Widget, targetWidget, Data));
					Root.OnDragAndDropStarted(Widget, targetWidget, Data);
					_originalColorScale = Widget.RenderSettings.ColorScale;
					Widget.WidgetRenderSettings renderSettings = Widget.RenderSettings;
					renderSettings.ColorScale *= ColorScaleWhileDragging;
					if (DragWidget != null)
					{
						Root.AddDropTarget(DragWidget);
						Rect rootRect = Root.RectProvider.ScreenRect;
						Vector2 anchor = new Vector2(Mathx.InverseLerp(rootRect.Left, rootRect.Right, Root.UIMouseLocation.X), Mathx.InverseLerp(rootRect.Top, rootRect.Bottom, Root.UIMouseLocation.Y));
						DragWidget.AnchorRect = new Rect(in anchor, in Vector2.Zero);
					}
				}
			}
			else if (IsDragging)
			{
				Widget targetWidget2 = GetTarget()?.Widget;
				DragAndDropState = ((targetWidget2 != null) ? DragAndDropState.Hovering : DragAndDropState.Dragging);
				if (!Root.UIMouseLocation.Equals(in _dragCursorPrevLoc))
				{
					DragAndDropMoved?.Invoke(this, new DragAndDropEventArgs(Widget, targetWidget2, Data));
					Root.OnDragAndDropMoved(Widget, targetWidget2, Data);
				}
				if (DragWidget != null)
				{
					Rect rootRect2 = Root.RectProvider.ScreenRect;
					Vector2 anchor2 = new Vector2(Mathx.InverseLerp(rootRect2.Left, rootRect2.Right, Root.UIMouseLocation.X), Mathx.InverseLerp(rootRect2.Top, rootRect2.Bottom, Root.UIMouseLocation.Y));
					DragWidget.AnchorRect = new Rect(in anchor2, in Vector2.Zero);
				}
			}
			_dragCursorPrevLoc = Root.UIMouseLocation;
		}
		else
		{
			EndDrag();
		}
	}

	/// <summary>
	/// Should be called to end the drag-and-drop operation.
	/// </summary>
	private void EndDrag()
	{
		if (_isPreDragging)
		{
			Widget.BeforeFrameInput -= ContinueDrag;
			_isPreDragging = false;
		}
		else if (IsDragging)
		{
			Widget.BeforeFrameInput -= ContinueDrag;
			IsDragging = false;
			if (DragWidget != null)
			{
				Root.RemoveDropTarget(DragWidget);
			}
			DragAndDropState = DragAndDropState.None;
			WidgetDragAndDropTarget target = GetTarget();
			if (target != null)
			{
				target.ReceiveDrop(Widget, Data);
				DragAndDropCompleted?.Invoke(this, new DragAndDropEventArgs(Widget, target.Widget, Data));
				Root.OnDragAndDropCompleted(Widget, target.Widget, Data);
			}
			else
			{
				DragAndDropCanceled?.Invoke(this, new DragAndDropEventArgs(Widget, null, Data));
				Root.OnDragAndDropCanceled(Widget, Data);
			}
			DragAndDropEnded?.Invoke(this, new DragAndDropEventArgs(Widget, target?.Widget, Data));
			Root.OnDragAndDropEnded(Widget, target?.Widget, Data);
			Widget.RenderSettings.ColorScale = _originalColorScale;
			if (DropSound != null)
			{
				App.Audio.Play(DropSound, AudioGroup ?? Root.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
			}
		}
	}

	/// <summary>
	/// Returns the potential target for the current cursor location.
	/// </summary>
	private WidgetDragAndDropTarget? GetTarget()
	{
		foreach (Widget w in Root.GetWidgetsUnderPoint(Root.UIMouseLocation, inputActiveOnly: true, frontOccludesBack: false, (Widget widget) => widget.IsMouseOver && widget != DragWidget))
		{
			foreach (WidgetDragAndDropTarget t in w.Components.GetAll<WidgetDragAndDropTarget>())
			{
				if (t.CanReceiveDropFrom(Widget, Data))
				{
					return t;
				}
			}
		}
		return null;
	}
}
