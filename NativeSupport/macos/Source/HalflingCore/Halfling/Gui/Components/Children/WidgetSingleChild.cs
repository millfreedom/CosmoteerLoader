using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;
using Halfling.Gui.Components.ToolTips;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Contains at most one child widget that is contained within the parent widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSingleChild<TChild> : WidgetComponent, IWidgetParent, IWidgetStatus, IDesiredSizeProvider, IFrameEvents where TChild : class, IChildWidget
{
	private readonly SimpleRectProvider _clientRect;

	private bool _widgetInputActive;

	private bool _widgetRenderingActive;

	private bool _suppressChildRectChanged;

	private bool _needsRefreshDesiredWidth;

	private bool _needsRefreshDesiredHeight;

	private Vector2 _desiredSize;

	private bool _isProcessingMouseStayed;

	private bool _hasQueuedMouseLeft;

	private bool _isMouseOver;

	private EventHandler<EventArgs>? e_inputActivated;

	private EventHandler<EventArgs>? e_inputDeactivated;

	private EventHandler<EventArgs>? e_renderingActivated;

	private EventHandler<EventArgs>? e_renderingDeactivated;

	private EventHandler<EventArgs>? e_beforeDraw;

	private EventHandler<EventArgs>? e_beforeDrawDescendants;

	private EventHandler<EventArgs>? e_afterDraw;

	private EventHandler<EventArgs>? e_afterDrawDescendants;

	private EventHandler<EventArgs>? e_beforeInput;

	private EventHandler<EventArgs>? e_beforeInputDescendants;

	private EventHandler<EventArgs>? e_afterInput;

	private EventHandler<EventArgs>? e_afterInputDescendants;

	private IRectProvider? p_rectProvider;

	private EventHandler<EventArgs>? e_desiredScreenWidthPotentiallyChanged;

	private EventHandler<EventArgs>? e_desiredScreenHeightPotentiallyChanged;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle in which the child is contained.
	/// </summary>
	public IRectProvider? RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_rectProvider)
			{
				Rect? oldRect = null;
				if (p_rectProvider != null)
				{
					WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnScreenRectChanged);
					oldRect = p_rectProvider.ScreenRect;
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnScreenRectChanged);
				Rect newRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldRect, newRect))
				{
					OnScreenRectChanged(p_rectProvider, new RectEventArgs(newRect, oldRect));
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the child widget to be contained within the parent widget.
	/// May set to null to not contain any child widget.
	/// </summary>
	[Serialize(Optional = true)]
	public TChild? Child
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null)
				{
					_renderNode.Remove(field.GetRenderNode());
					field.UnsetParent();
					field.SetRootRecursive(null);
					field.LocalRectChanged -= OnChildRectChanged;
					field.Status.RenderingActivated -= OnChildRenderingActivatedOrDeactivated;
					field.Status.RenderingDeactivated -= OnChildRenderingActivatedOrDeactivated;
					ChildUnset?.Invoke(this, new ChildEventArgs<TChild>(field));
				}
				field = value;
				if (field != null)
				{
					field.SetRootRecursive(Widget?.Root);
					field.SetParent(this);
					_renderNode.Add(field.GetRenderNode());
					InvalidateDesiredWidth();
					InvalidateDesiredHeight();
					field.LocalRectChanged += OnChildRectChanged;
					field.Status.RenderingActivated += OnChildRenderingActivatedOrDeactivated;
					field.Status.RenderingDeactivated += OnChildRenderingActivatedOrDeactivated;
					ChildSet?.Invoke(this, new ChildEventArgs<TChild>(field));
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this widget itself is set to be active regardless of it's parent's IsActive status.
	/// </summary>
	bool IWidgetStatus.SelfActive => SelfActive;

	/// <summary>
	/// Gets whether the parent widget will respond to user input when it is active.
	/// </summary>
	bool IWidgetStatus.IsInputActive
	{
		get
		{
			if (_widgetInputActive)
			{
				return SelfActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whehter this widget itself is set to respond to user input regardless of its parent's IsInputActive status.
	/// </summary>
	bool IWidgetStatus.SelfInputActive => true;

	/// <summary>
	/// Gets whether this widget's rendering is currently active.
	/// </summary>
	bool IWidgetStatus.IsRenderingActive
	{
		get
		{
			if (_widgetRenderingActive)
			{
				return SelfActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this widget will render itself assuming its parent's rendering is active.
	/// </summary>
	bool IWidgetStatus.IsSelfRenderingActive => SelfActive;

	/// <summary>
	/// Gets the IRectProvider that provides the rect of this parent.
	/// </summary>
	IRectProvider IWidgetParent.RectProvider => _clientRect;

	/// <summary>
	/// Gets the IWidgetStatus that provides the status of this parent.
	/// </summary>
	IWidgetStatus IWidgetParent.WidgetStatus => this;

	/// <summary>
	/// Gets the IFrameEvents that provides per-frame events from this parent.
	/// </summary>
	IFrameEvents IWidgetParent.FrameEvents => this;

	/// <summary>
	/// Gets the tool tip display object to use by default for displaying a tool tip when the child doesn't override it.
	/// </summary>
	IToolTipDisplay? IWidgetParent.ToolTipDisplay => Widget?.GetToolTipDisplay();

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenWidth
	{
		get
		{
			RefreshDesiredWidth();
			return _desiredSize.X;
		}
	}

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenHeight
	{
		get
		{
			RefreshDesiredHeight();
			return _desiredSize.Y;
		}
	}

	/// <summary>
	/// Invoked when a child is set to this component.
	/// </summary>
	public event EventHandler<ChildEventArgs<TChild>>? ChildSet;

	/// <summary>
	/// Invoked when a child is unset from this component.
	/// </summary>
	public event EventHandler<ChildEventArgs<TChild>>? ChildUnset;

	/// <summary>
	/// Invoked when the Widget's IsInputActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.InputActivated
	{
		add
		{
			e_inputActivated = (EventHandler<EventArgs>)Delegate.Combine(e_inputActivated, value);
		}
		remove
		{
			e_inputActivated = (EventHandler<EventArgs>)Delegate.Remove(e_inputActivated, value);
		}
	}

	/// <summary>
	/// Invoked when the Widget's IsInputActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.InputDeactivated
	{
		add
		{
			e_inputDeactivated = (EventHandler<EventArgs>)Delegate.Combine(e_inputDeactivated, value);
		}
		remove
		{
			e_inputDeactivated = (EventHandler<EventArgs>)Delegate.Remove(e_inputDeactivated, value);
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfInputActivated
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfInputDeactivated
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.RenderingActivated
	{
		add
		{
			e_renderingActivated = (EventHandler<EventArgs>)Delegate.Combine(e_renderingActivated, value);
		}
		remove
		{
			e_renderingActivated = (EventHandler<EventArgs>)Delegate.Remove(e_renderingActivated, value);
		}
	}

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.RenderingDeactivated
	{
		add
		{
			e_renderingDeactivated = (EventHandler<EventArgs>)Delegate.Combine(e_renderingDeactivated, value);
		}
		remove
		{
			e_renderingDeactivated = (EventHandler<EventArgs>)Delegate.Remove(e_renderingDeactivated, value);
		}
	}

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfRenderingActivated
	{
		add
		{
			Activated += value;
		}
		remove
		{
			Activated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfRenderingDeactivated
	{
		add
		{
			Deactivated += value;
		}
		remove
		{
			Deactivated -= value;
		}
	}

	/// <summary>
	/// Called immediately before the entire GUI is drawn to the screen.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameDraw
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameDrawDescendants += OnWidgetBeforeFrameDraw;
			}
			e_beforeDraw = (EventHandler<EventArgs>)Delegate.Combine(e_beforeDraw, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeDraw = (EventHandler<EventArgs>)Delegate.Remove(e_beforeDraw, value);
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameDrawDescendants -= OnWidgetBeforeFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the BeforeFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameDrawDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameDrawDescendants += OnWidgetBeforeFrameDraw;
			}
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeDrawDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeDrawDescendants, value);
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameDrawDescendants -= OnWidgetBeforeFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI is drawn to the screen.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameDraw
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterDraw == null && e_afterDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameDrawDescendants += OnWidgetAfterFrameDraw;
			}
			e_afterDraw = (EventHandler<EventArgs>)Delegate.Combine(e_afterDraw, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterDraw = (EventHandler<EventArgs>)Delegate.Remove(e_afterDraw, value);
			if (e_afterDraw == null && e_afterDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameDrawDescendants -= OnWidgetAfterFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the AfterFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameDrawDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterDraw == null && e_afterDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameDrawDescendants += OnWidgetAfterFrameDraw;
			}
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterDrawDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterDrawDescendants, value);
			if (e_afterDraw == null && e_afterDrawDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameDrawDescendants -= OnWidgetAfterFrameDraw;
			}
		}
	}

	/// <summary>
	/// Called immediately before the entire GUI handles user input.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameInput
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeInput == null && e_beforeInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameInputDescendants += OnWidgetBeforeFrameInput;
			}
			e_beforeInput = (EventHandler<EventArgs>)Delegate.Combine(e_beforeInput, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeInput = (EventHandler<EventArgs>)Delegate.Remove(e_beforeInput, value);
			if (e_beforeInput == null && e_beforeInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameInputDescendants -= OnWidgetBeforeFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the BeforeFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameInputDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeInput == null && e_beforeInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameInputDescendants += OnWidgetBeforeFrameInput;
			}
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeInputDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeInputDescendants, value);
			if (e_beforeInput == null && e_beforeInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).BeforeFrameInputDescendants -= OnWidgetBeforeFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI handles user input.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameInput
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterInput == null && e_afterInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameInputDescendants += OnWidgetAfterFrameInput;
			}
			e_afterInput = (EventHandler<EventArgs>)Delegate.Combine(e_afterInput, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterInput = (EventHandler<EventArgs>)Delegate.Remove(e_afterInput, value);
			if (e_afterInput == null && e_afterInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameInputDescendants -= OnWidgetAfterFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the AfterFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameInputDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterInput == null && e_afterInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameInputDescendants += OnWidgetAfterFrameInput;
			}
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterInputDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterInputDescendants, value);
			if (e_afterInput == null && e_afterInputDescendants == null && Widget != null)
			{
				((IFrameEvents)Widget).AfterFrameInputDescendants -= OnWidgetAfterFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from false to true.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfActivated
	{
		add
		{
			SelfActivated += value;
		}
		remove
		{
			SelfActivated -= value;
		}
	}

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from true to false.
	/// </summary>
	event EventHandler<EventArgs>? IWidgetStatus.SelfDeactivated
	{
		add
		{
			SelfDeactivated += value;
		}
		remove
		{
			SelfDeactivated -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenWidthPotentiallyChanged
	{
		add
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenWidthPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenWidthPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenHeightPotentiallyChanged
	{
		add
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenHeightPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenHeightPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Creates a new WidgetSingleChild component.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle in which the child is contained.</param>
	public WidgetSingleChild(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_clientRect = new SimpleRectProvider(Rect.Zero, this);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		RectProvider = rectProvider;
		OnScreenRectChanged(null, null);
	}

	/// <summary>
	/// Creates a new WidgetSingleChild component with the specified initial child.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle in which the child is contained.</param>
	public WidgetSingleChild(IRectProvider rectProvider, TChild child)
		: this(rectProvider)
	{
		Child = child;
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
	/// Returns the Widgets that are "chained" to this WidgetComponent, such as its children or drop target.
	/// This method should *not* return Widgets recursively.
	/// </summary>
	protected internal override IEnumerable<Widget> GetChainedWidgets()
	{
		if (Child is Widget widget)
		{
			yield return widget;
		}
	}

	/// <summary>
	/// Returns all of the widgets underneath the specified UI-relative point.
	/// </summary>
	/// <param name="inputActiveOnly">If true, only those widgets that are input-active will be returned.</param>
	/// <param name="frontOccludesBack">If true, widgets will block other widgets underneath from being returned.</param>
	/// <param name="condition">If not null, only those widgets satisfying this condition will be returned.</param>
	protected internal override IEnumerable<Widget> GetWidgetsUnderPoint(Vector2 uiPoint, bool inputActiveOnly = false, bool frontOccludesBack = false, Predicate<Widget>? condition = null)
	{
		if (Child is Widget widget)
		{
			return widget.GetWidgetsUnderPoint(uiPoint, inputActiveOnly, frontOccludesBack, condition);
		}
		return Enumerable.Empty<Widget>();
	}

	/// <summary>
	/// Invalidates the desired width and height of the children.
	/// </summary>
	protected void InvalidateDesiredSizes()
	{
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Invalidates the desired width of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected virtual void InvalidateDesiredWidth()
	{
		if (!_needsRefreshDesiredWidth)
		{
			_needsRefreshDesiredWidth = true;
			e_desiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Invalidates the desired height of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected virtual void InvalidateDesiredHeight()
	{
		if (!_needsRefreshDesiredHeight)
		{
			_needsRefreshDesiredHeight = true;
			e_desiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Should be called before a desired width is retrieved to make sure that it is up to date.
	/// </summary>
	private void RefreshDesiredWidth()
	{
		if (_needsRefreshDesiredWidth)
		{
			_desiredSize = (SelfActive ? CalculateDesiredSizes() : Vector2.Zero);
			_needsRefreshDesiredWidth = false;
			_needsRefreshDesiredHeight = false;
		}
	}

	/// <summary>
	/// Should be called before a desired height is retrieved to make sure that it is up to date.
	/// </summary>
	private void RefreshDesiredHeight()
	{
		if (_needsRefreshDesiredHeight)
		{
			_desiredSize = (SelfActive ? CalculateDesiredSizes() : Vector2.Zero);
			_needsRefreshDesiredHeight = false;
			_needsRefreshDesiredWidth = false;
		}
	}

	/// <summary>
	/// Calculates and returns the total desired sizes encompassing all of the children.
	/// </summary>
	protected virtual Vector2 CalculateDesiredSizes()
	{
		if (Child != null)
		{
			return GetChildDesiredRect().BottomRightCorner;
		}
		return Vector2.Zero;
	}

	/// <summary>
	/// Returns the desired screen-relative rect of the specified child for the purposes of calculating the desired size of this component.
	/// </summary>
	protected Rect GetChildDesiredRect()
	{
		Rect childDesiredRect = Child.LocalRect;
		if (Child is Widget childWidget)
		{
			if (childWidget.AutoSize.AutoWidthMode != AutoSizeMode.Disable)
			{
				float newWidth = childWidget.AutoSize.DesiredScreenWidth;
				float anchorX = childDesiredRect.X + childDesiredRect.Width * childWidget.AutoSize.Anchor.X;
				childDesiredRect.X = anchorX - newWidth * childWidget.AutoSize.Anchor.X;
				childDesiredRect.Width = newWidth;
			}
			if (childWidget.AutoSize.AutoHeightMode != AutoSizeMode.Disable)
			{
				float newHeight = childWidget.AutoSize.DesiredScreenHeight;
				float anchorY = childDesiredRect.Y + childDesiredRect.Height * childWidget.AutoSize.Anchor.Y;
				childDesiredRect.Y = anchorY - newHeight * childWidget.AutoSize.Anchor.Y;
				childDesiredRect.Height = newHeight;
			}
		}
		return childDesiredRect;
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		return OnMouseStayed(ref childReacted);
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseStayed(ref bool childReacted)
	{
		if (_clientRect.ScreenRect.Contains(Root.UIMouseLocation))
		{
			_isMouseOver = true;
			_isProcessingMouseStayed = true;
			bool reacted = Child?.OnMouseInParent(childReacted) ?? false;
			childReacted |= reacted;
			_isProcessingMouseStayed = false;
			if (_hasQueuedMouseLeft)
			{
				ProcessMouseLeft();
				_hasQueuedMouseLeft = false;
			}
			return reacted;
		}
		OnMouseLeft();
		return false;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal override void OnMouseLeft()
	{
		if (_isMouseOver)
		{
			if (_isProcessingMouseStayed)
			{
				_hasQueuedMouseLeft = true;
			}
			else
			{
				ProcessMouseLeft();
			}
		}
	}

	/// <summary>
	/// Called when the UI scale of the gui has changed.
	/// </summary>
	protected internal override void OnUIScaleChanged(float newScale)
	{
		Child?.OnUIScaleChanged(newScale);
	}

	/// <summary>
	/// Sends OnMouseLeftParent events to all of the visible children.
	/// </summary>
	private void ProcessMouseLeft()
	{
		_isMouseOver = false;
		Child?.OnMouseLeftParent();
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		if (e_beforeDraw != null || e_beforeDrawDescendants != null)
		{
			((IFrameEvents)Widget).BeforeFrameDrawDescendants += OnWidgetBeforeFrameDraw;
		}
		if (e_afterDraw != null || e_afterDrawDescendants != null)
		{
			((IFrameEvents)Widget).AfterFrameDrawDescendants += OnWidgetAfterFrameDraw;
		}
		if (e_beforeInput != null || e_beforeInputDescendants != null)
		{
			((IFrameEvents)Widget).BeforeFrameInputDescendants += OnWidgetBeforeFrameInput;
		}
		if (e_afterInput != null || e_afterInputDescendants != null)
		{
			((IFrameEvents)Widget).AfterFrameInputDescendants += OnWidgetAfterFrameInput;
		}
		Child?.SetRootRecursive(widget.Root);
		widget.RootChanged += OnRootChanged;
		Widget.RenderingActivated += OnWidgetRenderingActivated;
		Widget.RenderingDeactivated += OnWidgetRenderingDeactivated;
		_widgetRenderingActive = Widget.IsRenderingActive;
		if (_widgetRenderingActive && SelfActive)
		{
			e_renderingActivated?.Invoke(this, EventArgs.Empty);
		}
		Widget.InputActivated += OnWidgetInputActivated;
		Widget.InputDeactivated += OnWidgetInputDeactivated;
		_widgetInputActive = Widget.IsInputActive;
		if (_widgetInputActive && SelfActive)
		{
			e_inputActivated?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		if (e_beforeDraw != null || e_beforeDrawDescendants != null)
		{
			((IFrameEvents)widget).BeforeFrameDrawDescendants -= OnWidgetBeforeFrameDraw;
		}
		if (e_afterDraw != null || e_afterDrawDescendants != null)
		{
			((IFrameEvents)widget).AfterFrameDrawDescendants -= OnWidgetAfterFrameDraw;
		}
		if (e_beforeInput != null || e_beforeInputDescendants != null)
		{
			((IFrameEvents)widget).BeforeFrameInputDescendants -= OnWidgetBeforeFrameInput;
		}
		if (e_afterInput != null || e_afterInputDescendants != null)
		{
			((IFrameEvents)widget).AfterFrameInputDescendants -= OnWidgetAfterFrameInput;
		}
		widget.InputActivated -= OnWidgetInputActivated;
		widget.InputDeactivated -= OnWidgetInputDeactivated;
		if (_widgetInputActive)
		{
			_widgetInputActive = false;
			if (SelfActive)
			{
				e_inputDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
		widget.RenderingActivated -= OnWidgetRenderingActivated;
		widget.RenderingDeactivated -= OnWidgetRenderingDeactivated;
		if (_widgetRenderingActive)
		{
			_widgetRenderingActive = false;
			if (SelfActive)
			{
				e_renderingDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
		widget.RootChanged -= OnRootChanged;
		Child?.SetRootRecursive(null);
	}

	/// <summary>
	/// Called when this component becomes self-active.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		if (_widgetRenderingActive)
		{
			e_renderingActivated?.Invoke(this, EventArgs.Empty);
		}
		if (_widgetInputActive)
		{
			e_inputActivated?.Invoke(this, EventArgs.Empty);
		}
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Called when this component becomes self-inactive.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		if (_widgetRenderingActive)
		{
			e_renderingDeactivated?.Invoke(this, EventArgs.Empty);
		}
		if (_widgetInputActive)
		{
			e_inputDeactivated?.Invoke(this, EventArgs.Empty);
		}
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Called when the attached Widget's Root has changed.
	/// </summary>
	private void OnRootChanged(object? sender, EventArgs e)
	{
		Child?.SetRootRecursive(Widget.Root);
	}

	/// <summary>
	/// Called when the parent's screen rect is changed.
	/// </summary>
	private void OnScreenRectChanged(object? sender, RectEventArgs? e)
	{
		_suppressChildRectChanged = true;
		_clientRect.ScreenRect = RectProvider.ScreenRect;
		_suppressChildRectChanged = false;
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Called when the screen rect of an individual child has changed.
	/// </summary>
	private void OnChildRectChanged(object? sender, RectEventArgs e)
	{
		if (!_suppressChildRectChanged)
		{
			InvalidateDesiredWidth();
			InvalidateDesiredHeight();
		}
	}

	/// <summary>
	/// Called when a child's rendering has been activated or deactivated.
	/// </summary>
	private void OnChildRenderingActivatedOrDeactivated(object? sender, EventArgs e)
	{
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Called when the widget's IsInputActive property becomes true.
	/// </summary>
	private void OnWidgetInputActivated(object? sender, EventArgs e)
	{
		if (!_widgetInputActive)
		{
			_widgetInputActive = true;
			if (SelfActive)
			{
				e_inputActivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the widget's IsInputActive property becomes false.
	/// </summary>
	private void OnWidgetInputDeactivated(object? sender, EventArgs e)
	{
		if (_widgetInputActive)
		{
			_widgetInputActive = false;
			if (SelfActive)
			{
				e_inputDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the widget's BeforeFrameDrawDescendants event is fired.
	/// </summary>
	private void OnWidgetBeforeFrameDraw(object? sender, EventArgs e)
	{
		e_beforeDraw?.Invoke(this, EventArgs.Empty);
		e_beforeDrawDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the widget's IsRenderingActive property becomes true.
	/// </summary>
	private void OnWidgetRenderingActivated(object? sender, EventArgs e)
	{
		if (!_widgetRenderingActive)
		{
			_widgetRenderingActive = true;
			if (SelfActive)
			{
				e_renderingActivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the widget's IsRenderingActive property becomes false.
	/// </summary>
	private void OnWidgetRenderingDeactivated(object? sender, EventArgs e)
	{
		if (_widgetRenderingActive)
		{
			_widgetRenderingActive = false;
			if (SelfActive)
			{
				e_renderingDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the widget's AfterFrameDrawDescendants event is fired.
	/// </summary>
	private void OnWidgetAfterFrameDraw(object? sender, EventArgs e)
	{
		e_afterDraw?.Invoke(this, EventArgs.Empty);
		e_afterDrawDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the widget's BeforeFrameInputDescendants event is fired.
	/// </summary>
	private void OnWidgetBeforeFrameInput(object? sender, EventArgs e)
	{
		e_beforeInput?.Invoke(this, EventArgs.Empty);
		e_beforeInputDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the widget's AfterFrameInputDescendants event is fired.
	/// </summary>
	private void OnWidgetAfterFrameInput(object? sender, EventArgs e)
	{
		e_afterInput?.Invoke(this, EventArgs.Empty);
		e_afterInputDescendants?.Invoke(this, EventArgs.Empty);
	}
}
