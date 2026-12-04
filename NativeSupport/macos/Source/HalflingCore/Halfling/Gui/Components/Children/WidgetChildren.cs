using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Components.Values;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Contains a list of child widgets that are contained within the parent widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetChildren<TChild> : WidgetComponent, IWidgetParent, IChildRaiseable, IWidgetStatus, IDesiredSizeProvider, IContentsBoundsProvider, IFrameEvents, IList<TChild>, ICollection<TChild>, IEnumerable<TChild>, IEnumerable, IGenericSerializable, IGenericContentDeserializable where TChild : class, IChildWidget
{
	/// <summary>
	/// Contains a reference to a child widget along with other needed information.
	/// </summary>
	private class ChildInfo
	{
		public readonly TChild Child;

		public readonly InternalNode RenderNodeToggle;

		public bool IsInVisibleChildrenList;

		public ChildInfo(TChild child, InternalNode renderNodeToggle)
		{
			Child = child;
			RenderNodeToggle = renderNodeToggle;
		}
	}

	private readonly List<TChild> _children = new List<TChild>();

	private readonly List<TChild> _visibleChildren = new List<TChild>();

	private readonly List<TChild> _visibleChildrenCopy = new List<TChild>();

	private readonly Dictionary<TChild, ChildInfo> _childInfos = new Dictionary<TChild, ChildInfo>();

	private readonly SimpleRectProvider _clipRect;

	private readonly SimpleMaxRectProvider _clientRect;

	private readonly SimpleRectProvider _offsetClientRect;

	private bool _widgetInputActive;

	private bool _widgetRenderingActive;

	private bool _suppressChildRectChanged;

	private bool _needsRefreshDesiredWidth;

	private bool _needsRefreshDesiredHeight;

	private bool _needsRefreshContentsBounds;

	private Vector2 _desiredSize;

	private Rect _contentsBounds;

	private bool _isProcessingMouseStayed;

	private bool _hasQueuedMouseLeft;

	private IDisposable? _dataBinder;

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

	private IRectProvider p_rectProvider;

	private EventHandler<EventArgs>? e_desiredScreenWidthPotentiallyChanged;

	private EventHandler<EventArgs>? e_desiredScreenHeightPotentiallyChanged;

	private EventHandler<EventArgs>? e_contentsBoundsPotentiallyChanged;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle in which the children are contained.
	/// </summary>
	public IRectProvider RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		[MemberNotNull("p_rectProvider")]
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
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectChanged);
					WeakEventHandler.Unsubscribe<IRectProvider, EventArgs>(RectProvider, "MaxScreenSizeChanged", OnMaxScreenSizeChanged);
					oldRect = p_rectProvider.ScreenRect;
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectChanged);
				WeakEventHandler.Subscribe<IRectProvider, EventArgs>(RectProvider, "MaxScreenSizeChanged", OnMaxScreenSizeChanged);
				Rect newRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldRect, newRect))
				{
					OnScreenRectChanged(p_rectProvider, new RectEventArgs(newRect, oldRect));
				}
			}
		}
	}

	/// <summary>
	/// Gets the number of children in this list.
	/// </summary>
	public int Count => _children.Count;

	/// <summary>
	/// Gets or sets the child at the specified index.
	/// </summary>
	public TChild this[int index]
	{
		get
		{
			return _children[index];
		}
		set
		{
			if (value != _children[index])
			{
				RemoveAt(index);
				Insert(index, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets the distances from the widget's borders outside of which children will not be rendered (assuming ClipChildren is true).
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders ClipPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				OnScreenRectChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the distances from the widget's ClipScreenRect that together define the client rectangle in which children are contained.
	/// The border padding is cumulative with the clip padding.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders BorderPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				OnScreenRectChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether all out-of-view children are culled so that they will not be rendered.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool CullChildren
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshAllVisibility();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether any pixels outside of the ClientScreenRect will be clipped (not rendered).
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ClipChildren
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshClipper();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether any children whose rendering is being forced will also force their parent to render.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ChildrenForceParentRendering { get; set; }

	/// <summary>
	/// Gets or sets whether children will be rendered last-to-first instead of first-to-last.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ReverseRenderOrder
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RebuildRenderList();
			}
		}
	}

	/// <summary>
	/// Gets or sets the object that provides a pixel amount by which to offset all children.
	/// The clipping/visibility region will not be moved. If no offset provider is specified, then the offset is assumed to be Vector2.Zero.
	/// </summary>
	public IValueProvider<Vector2>? OffsetProvider
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null)
				{
					WeakEventHandler.Unsubscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(field, "ValueChanged", OnOffsetChanged);
				}
				field = value;
				if (field != null)
				{
					WeakEventHandler.Subscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(field, "ValueChanged", OnOffsetChanged);
				}
				OnOffsetChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle outside of which children will not be rendered (assuming ClipChildren is true).
	/// </summary>
	public Rect ClipScreenRect => _clipRect.ScreenRect;

	/// <summary>
	/// Gets the screen-relative rectangle of the area in which the children are contained, before being translated by the Offset property.
	/// </summary>
	public Rect ClientScreenRect => _clientRect.ScreenRect;

	/// <summary>
	/// Gets the maximum allowed size for the <see cref="P:Halfling.Gui.Components.Children.WidgetChildren`1.ClientScreenRect" />.
	/// </summary>
	public Vector2 ClientScreenMaxSize => _clientRect.MaxScreenSize;

	/// <summary>
	/// Gets the screen-relative rectangle of the area in which the children are contained, translated by the value of the Offset property.
	/// This is the rectangle that child coordinates are defined relative to.
	/// </summary>
	public Rect OffsetClientScreenRect => _offsetClientRect.ScreenRect;

	/// <summary>
	/// Gets the list of children which are currently visible.
	/// </summary>
	public ReadOnlyCollection<TChild> VisibleChildren { get; }

	/// <summary>
	/// Gets whether the mouse cursor is currently over the ClipScreenRect.
	/// </summary>
	public bool IsMouseOver { get; private set; }

	/// <summary>
	/// Returns false.
	/// </summary>
	bool ICollection<TChild>.IsReadOnly => false;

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
	/// Gets whether this widget itself is set to respond to user input regardless of its parent's IsInputActive status.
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
	IRectProvider IWidgetParent.RectProvider => _offsetClientRect;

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
	/// Gets the container-relative bounds around the contents of the widget.
	/// </summary>
	Rect IContentsBoundsProvider.ContentsBounds
	{
		get
		{
			RefreshContentsBounds();
			return _contentsBounds;
		}
	}

	/// <summary>
	/// Invoked when a child is added to this list.
	/// </summary>
	public event EventHandler<ChildEventArgs<TChild>>? ChildAdded;

	/// <summary>
	/// Invoked when a child is removed from this list.
	/// </summary>
	public event EventHandler<ChildEventArgs<TChild>>? ChildRemoved;

	/// <summary>
	/// Invoked when the order of the children in this list has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ChildOrderChanged;

	/// <summary>
	/// Invoked when the ClipScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClipScreenRectChanged
	{
		add
		{
			_clipRect.ScreenRectChanged += value;
		}
		remove
		{
			_clipRect.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the ClipScreenRect property's location has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClipScreenRectLocationChanged
	{
		add
		{
			_clipRect.ScreenRectLocationChanged += value;
		}
		remove
		{
			_clipRect.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the ClipScreenRect property's size has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClipScreenRectSizeChanged
	{
		add
		{
			_clipRect.ScreenRectSizeChanged += value;
		}
		remove
		{
			_clipRect.ScreenRectSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the ClientScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClientScreenRectChanged
	{
		add
		{
			_clientRect.ScreenRectChanged += value;
		}
		remove
		{
			_clientRect.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the ClientScreenRect property's location has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClientScreenRectLocationChanged
	{
		add
		{
			_clientRect.ScreenRectLocationChanged += value;
		}
		remove
		{
			_clientRect.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the ClientScreenRect property's size has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ClientScreenRectSizeChanged
	{
		add
		{
			_clientRect.ScreenRectSizeChanged += value;
		}
		remove
		{
			_clientRect.ScreenRectSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the maximum allowed size of the <see cref="P:Halfling.Gui.Components.Children.WidgetChildren`1.ClientScreenRect" /> has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ClientMaxScreenSizeChanged
	{
		add
		{
			_clientRect.MaxScreenSizeChanged += value;
		}
		remove
		{
			_clientRect.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the OffsetClientScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? OffsetClientScreenRectChanged
	{
		add
		{
			_offsetClientRect.ScreenRectChanged += value;
		}
		remove
		{
			_offsetClientRect.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the OffsetClientScreenRect property's location has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? OffsetClientScreenRectLocationChanged
	{
		add
		{
			_offsetClientRect.ScreenRectLocationChanged += value;
		}
		remove
		{
			_offsetClientRect.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the OffsetClientScreenRect property's size has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? OffsetClientScreenRectSizeChanged
	{
		add
		{
			_offsetClientRect.ScreenRectSizeChanged += value;
		}
		remove
		{
			_offsetClientRect.ScreenRectSizeChanged -= value;
		}
	}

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
	/// Invoked when the ContentsBounds property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IContentsBoundsProvider.ContentsBoundsPotentiallyChanged
	{
		add
		{
			e_contentsBoundsPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_contentsBoundsPotentiallyChanged, value);
		}
		remove
		{
			e_contentsBoundsPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_contentsBoundsPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Creates a new WidgetChildren component.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle in which the children are contained.</param>
	public WidgetChildren(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_clipRect = new SimpleRectProvider(Rect.Zero, this);
		_clientRect = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		_offsetClientRect = new SimpleRectProvider(Rect.Zero, this);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		VisibleChildren = _visibleChildren.AsReadOnly();
		RectProvider = rectProvider;
		OnScreenRectChanged(null, null);
	}

	/// <summary>
	/// Copies settings from the specified WidgetChildren component.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// Does not clone or copy the actual children contained.
	/// </summary>
	public void CopySettingsFrom<T>(WidgetChildren<T> other) where T : class, IChildWidget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		ClipPadding = other.ClipPadding;
		BorderPadding = other.BorderPadding;
		CullChildren = other.CullChildren;
		ClipChildren = other.ClipChildren;
		ChildrenForceParentRendering = other.ChildrenForceParentRendering;
		ReverseRenderOrder = other.ReverseRenderOrder;
	}

	/// <summary>
	/// Adds the specified child to this list.
	/// </summary>
	public void Add(TChild child)
	{
		Insert(Count, child);
	}

	/// <summary>
	/// Adds the specified children to this list.
	/// </summary>
	public void AddRange(IEnumerable<TChild> children)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		foreach (TChild child in children)
		{
			Add(child);
		}
	}

	/// <summary>
	/// Inserts the specified child into this list at the specified index.
	/// </summary>
	public void Insert(int index, TChild child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		child.SetRootRecursive(Widget?.Root);
		child.SetParent(this);
		_children.Insert(index, child);
		ChildInfo info = new ChildInfo(child, new InternalNode());
		info.RenderNodeToggle.Add(child.GetRenderNode());
		_childInfos.Add(child, info);
		_renderNode.Insert(GetInsertChildRenderIndex(index), info.RenderNodeToggle);
		RefreshVisibilityOf(info);
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
		InvalidateContentsBounds();
		child.LocalRectChanged += OnChildRectChanged;
		child.Status.SelfActivated += OnChildActivatedOrDeactivated;
		child.Status.SelfDeactivated += OnChildActivatedOrDeactivated;
		child.Status.SelfRenderingActivated += OnChildRenderingActivatedOrDeactivated;
		child.Status.SelfRenderingDeactivated += OnChildRenderingActivatedOrDeactivated;
		child.HasIdentityTransformChanged += OnChildHasIdentityTransformChanged;
		ChildAdded?.Invoke(this, new ChildEventArgs<TChild>(child));
	}

	/// <summary>
	/// Inserts the specified new child such that it appears underneath the specified existing child.
	/// </summary>
	public void InsertBelow(TChild existingChild, TChild newChild)
	{
		if (existingChild == null)
		{
			throw new ArgumentNullException("existingChild");
		}
		if (newChild == null)
		{
			throw new ArgumentNullException("newChild");
		}
		int index = IndexOf(existingChild);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified existing child has not been added to this WidgetChildren.");
		}
		Insert(index, newChild);
	}

	/// <summary>
	/// Inserts the specified new child such that it appears above the specified existing child.
	/// </summary>
	public void InsertAbove(TChild existingChild, TChild newChild)
	{
		if (existingChild == null)
		{
			throw new ArgumentNullException("existingChild");
		}
		if (newChild == null)
		{
			throw new ArgumentNullException("newChild");
		}
		int index = IndexOf(existingChild);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified existing child has not been added to this WidgetChildren.");
		}
		Insert(index + 1, newChild);
	}

	/// <summary>
	/// Removes the specified child from this list.
	/// </summary>
	public bool Remove(TChild child)
	{
		int index = IndexOf(child);
		if (index >= 0)
		{
			RemoveAt(index);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the child at the specified index.
	/// </summary>
	public void RemoveAt(int index)
	{
		TChild child = _children[index];
		child.LocalRectChanged -= OnChildRectChanged;
		child.Status.SelfActivated -= OnChildActivatedOrDeactivated;
		child.Status.SelfDeactivated -= OnChildActivatedOrDeactivated;
		child.Status.SelfRenderingActivated -= OnChildRenderingActivatedOrDeactivated;
		child.Status.SelfRenderingDeactivated -= OnChildRenderingActivatedOrDeactivated;
		child.HasIdentityTransformChanged -= OnChildHasIdentityTransformChanged;
		ChildInfo info = _childInfos[child];
		if (info.IsInVisibleChildrenList)
		{
			_visibleChildren.Remove(child);
		}
		_children.RemoveAt(index);
		_childInfos.Remove(child);
		_renderNode.RemoveAt(GetExistingChildRenderIndex(index));
		child.UnsetParent();
		child.SetRootRecursive(null);
		info.RenderNodeToggle.Clear();
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
		InvalidateContentsBounds();
		ChildRemoved?.Invoke(this, new ChildEventArgs<TChild>(child));
	}

	/// <summary>
	/// Removes all of the children in this list.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			RemoveAt(Count - 1);
		}
	}

	/// <summary>
	/// Returns whether this list contains the specified child.
	/// </summary>
	public bool Contains(TChild child)
	{
		return _children.Contains(child);
	}

	/// <summary>
	/// Returns the index of the specified child, or -1 if not found.
	/// </summary>
	public int IndexOf(TChild child)
	{
		return _children.IndexOf(child);
	}

	/// <summary>
	/// Copies the children in this list to the specified array.
	/// </summary>
	void ICollection<TChild>.CopyTo(TChild[] array, int arrayIndex)
	{
		_children.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Moves the specified child to the specified index position in the list of children.
	/// </summary>
	public void MoveChild(TChild child, int newIndex)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		if (newIndex < 0 || newIndex >= Count)
		{
			throw new ArgumentOutOfRangeException("newIndex");
		}
		int oldIndex = IndexOf(child);
		if (oldIndex < 0)
		{
			throw new InvalidOperationException("The list does not contain the specified child.");
		}
		if (newIndex != oldIndex)
		{
			ChildInfo info = _childInfos[child];
			_children.RemoveAt(oldIndex);
			_renderNode.RemoveAt(GetExistingChildRenderIndex(oldIndex));
			_children.Insert(newIndex, child);
			_renderNode.Insert(GetInsertChildRenderIndex(newIndex), info.RenderNodeToggle);
			if (info.IsInVisibleChildrenList)
			{
				_visibleChildren.Remove(child);
				_visibleChildren.Insert(_GetVisibilityInsertIndex(), child);
			}
			ChildOrderChanged?.Invoke(this, EventArgs.Empty);
		}
		int _GetVisibilityInsertIndex()
		{
			for (int i = newIndex - 1; i >= 0; i--)
			{
				TChild c = _children[i];
				int index = _visibleChildren.IndexOf(c);
				if (index >= 0)
				{
					return index + 1;
				}
			}
			return 0;
		}
	}

	/// <summary>
	/// Raises the specified child to the front of this list so that it
	/// handles user input first and is rendered on top of the other children.
	/// </summary>
	public void RaiseToFront(TChild child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		MoveChild(child, _children.Count - 1);
	}

	/// <summary>
	/// Raises the specified child to the front of this list so that it
	/// handles user input first and is rendered on top of the other children.
	/// </summary>
	void IChildRaiseable.RaiseToFront(IChildWidget child)
	{
		RaiseToFront((TChild)child);
	}

	/// <summary>
	/// Lowers the specified child to the back of this list so that it
	/// handles user input last and is rendered beneath the other children.
	/// </summary>
	public void LowerToBack(TChild child)
	{
		if (child == null)
		{
			throw new ArgumentNullException("child");
		}
		MoveChild(child, 0);
	}

	/// <summary>
	/// Sorts the children in this list using the default comparer.
	/// </summary>
	public void Sort()
	{
		using TempList<TChild> oldOrder = TempList<TChild>.Alloc(_children);
		_children.StableSort();
		if (!_children.SequenceEqual(oldOrder))
		{
			RebuildRenderList();
			RebuildVisibilityList();
			ChildOrderChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Sorts the children in this list using the specified comparer.
	/// </summary>
	public void Sort(IComparer<TChild> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		using TempList<TChild> oldOrder = TempList<TChild>.Alloc(_children);
		_children.StableSort(comparer);
		if (!_children.SequenceEqual(oldOrder))
		{
			RebuildRenderList();
			RebuildVisibilityList();
			ChildOrderChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Sorts a range of children in this list using the specified comparer.
	/// </summary>
	public void Sort(int index, int count, IComparer<TChild> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		using TempList<TChild> oldOrder = TempList<TChild>.Alloc(_children);
		_children.StableSort(index, count, comparer);
		if (!_children.SequenceEqual(oldOrder))
		{
			RebuildRenderList();
			RebuildVisibilityList();
			ChildOrderChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Sorts the children in this list using the specified comparison.
	/// </summary>
	public void Sort(Comparison<TChild> comparison)
	{
		if (comparison == null)
		{
			throw new ArgumentNullException("comparison");
		}
		using TempList<TChild> oldOrder = TempList<TChild>.Alloc(_children);
		_children.StableSort(comparison);
		if (!_children.SequenceEqual(oldOrder))
		{
			RebuildRenderList();
			RebuildVisibilityList();
			ChildOrderChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Binds the contents of this WidgetChildren to the specified data source. This WidgetChildren must not contain any children not created by the data binding.
	/// If this WidgetChildren is already bound to another data source, the existing binding will be removed and replaced with the new binding.
	/// </summary>
	/// <param name="dataSource">The source of data used to populate the children.</param>
	/// <param name="widgetCreator">The callback to invoke when a new widget needs to be created for a particular data.</param>
	/// <param name="widgetUpdater">If not null, the callback to invoke when a widget needs to be updated with new data. If null, the widget will be destroyed and re-created using the widgetCreator callback.</param>
	/// <returns>The DataBinder object that handles the actual creation, updating, and removal of the child widgets.</returns>
	public DataBinder<TChild, TData> BindToData<TData>(IDataSource<TData> dataSource, DataBinder<TChild, TData>.WidgetCreator widgetCreator, DataBinder<TChild, TData>.WidgetUpdater? widgetUpdater = null)
	{
		_dataBinder?.Dispose();
		return (DataBinder<TChild, TData>)(_dataBinder = new DataBinder<TChild, TData>(this, dataSource, widgetCreator, widgetUpdater));
	}

	/// <summary>
	/// Binds the contents of this WidgetChildren to the specified data source. This WidgetChildren must not contain any children not created by the data binding.
	/// If this WidgetChildren is already bound to another data source, the existing binding will be removed and replaced with the new binding.
	/// </summary>
	/// <param name="staticList">A list that will be used to create the children. The contents of this list is assumed to never change.</param>
	/// <param name="widgetCreator">The callback to invoke when a new widget needs to be created for a particular data.</param>
	/// <param name="widgetUpdater">If not null, the callback to invoke when a widget needs to be updated with new data. If null, the widget will be destroyed and re-created using the widgetCreator callback.</param>
	/// <returns>The DataBinder object that handles the actual creation, updating, and removal of the child widgets.</returns>
	public DataBinder<TChild, TData> BindToData<TData>(IList<TData> staticList, DataBinder<TChild, TData>.WidgetCreator widgetCreator, DataBinder<TChild, TData>.WidgetUpdater? widgetUpdater = null)
	{
		_dataBinder?.Dispose();
		return (DataBinder<TChild, TData>)(_dataBinder = new DataBinder<TChild, TData>(this, staticList, widgetCreator, widgetUpdater));
	}

	/// <summary>
	/// Returns an enumerator that iterates through the children in this list.
	/// </summary>
	public IEnumerator<TChild> GetEnumerator()
	{
		return _children.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the children in this list.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Converts the specified screen-relative point to a point in the children's coordinate space.
	/// </summary>
	public Vector2 ScreenToChildrenPoint(Vector2 point)
	{
		return point - _offsetClientRect.ScreenRect.Location;
	}

	/// <summary>
	/// Converts the specified point in the children's coordinate space to a screen-relative point.
	/// </summary>
	public Vector2 ChildrenToScreenPoint(Vector2 point)
	{
		return point + _offsetClientRect.ScreenRect.Location;
	}

	/// <summary>
	/// Converts the specified screen-relative rect to a rect in the children's coordinate space.
	/// </summary>
	public Rect ScreenToChildrenRect(Rect rect)
	{
		return new Rect(ScreenToChildrenPoint(rect.Location), rect.Size);
	}

	/// <summary>
	/// Converts the specified rect in the children's coordinate space to a screen-relative rect.
	/// </summary>
	public Rect ChildrenToScreenRect(Rect rect)
	{
		return new Rect(ChildrenToScreenPoint(rect.Location), rect.Size);
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	bool IWidgetParent.SuppressChildAutoWidth(Widget widget)
	{
		return SuppressChildAutoWidth(widget);
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	bool IWidgetParent.SuppressChildAutoHeight(Widget widget)
	{
		return SuppressChildAutoHeight(widget);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer, progressTracker);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ReadContentFrom(reader, progressTracker);
	}

	/// <summary>
	/// Writes this WidgetChildren to the specified GenericSerialWriter.
	/// </summary>
	protected virtual void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker)
	{
		using (progressTracker?.BeginSubOperation(2f))
		{
			writer.ReflectiveWrite(this, progressTracker);
			progressTracker?.IncreaseProgress(1f);
			writer.WriteToPath("Widgets", this, typeof(IList<TChild>));
			progressTracker?.IncreaseProgress(1f);
		}
	}

	/// <summary>
	/// Reads the content of this WidgetChildren from the specified GenericSerialReader.
	/// </summary>
	protected virtual void ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker)
	{
		using (progressTracker?.BeginSubOperation(2f))
		{
			reader.ReflectiveRead(this, forceNoOption: false, progressTracker);
			progressTracker?.IncreaseProgress(1f);
			reader.TryReadContentFromPath("Widgets", this, typeof(IList<TChild>));
			progressTracker?.IncreaseProgress(1f);
		}
	}

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// Once deactivated, this method will be called every frame until all such methods of all components return false.
	/// </summary>
	protected internal override bool ShouldForceWidgetRenderingWhenInactive()
	{
		if (!ChildrenForceParentRendering)
		{
			return false;
		}
		foreach (TChild child in _children)
		{
			if (child.ShouldForceWidgetRenderingWhenInactive(recurseToChainedWidgets: false))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the Widgets that are "chained" to this WidgetComponent, such as its children or drop target.
	/// This method should *not* return Widgets recursively.
	/// </summary>
	protected internal override IEnumerable<Widget> GetChainedWidgets()
	{
		using IEnumerator<TChild> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TChild child = enumerator.Current;
			if (child is Widget widget)
			{
				yield return widget;
			}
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
		for (int i = 0; i < Count; i++)
		{
			int index = (ReverseRenderOrder ? i : (Count - i - 1));
			object obj = this[index];
			if (!(obj is Widget child))
			{
				continue;
			}
			foreach (Widget item in child.GetWidgetsUnderPoint(uiPoint, inputActiveOnly, frontOccludesBack, condition))
			{
				yield return item;
			}
			if (frontOccludesBack && child.IsActive && child.ScreenRect.Contains(in uiPoint))
			{
				break;
			}
		}
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	protected virtual bool SuppressChildAutoWidth(Widget widget)
	{
		return false;
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	protected virtual bool SuppressChildAutoHeight(Widget widget)
	{
		return false;
	}

	/// <summary>
	/// Clears and rebuilds the render list from scratch.
	/// This is an expensive operation and should only be performed when absolutely necessary.
	/// </summary>
	private void RebuildRenderList()
	{
		_renderNode.Clear();
		if (ReverseRenderOrder)
		{
			for (int i = _children.Count - 1; i >= 0; i--)
			{
				ChildInfo info = _childInfos[_children[i]];
				_renderNode.Add(info.RenderNodeToggle);
			}
		}
		else
		{
			for (int j = 0; j < _children.Count; j++)
			{
				ChildInfo info2 = _childInfos[_children[j]];
				_renderNode.Add(info2.RenderNodeToggle);
			}
		}
	}

	/// <summary>
	/// Given the specified index of a child widget, returns the index at which it exists in the render list.
	/// </summary>
	private int GetExistingChildRenderIndex(int childIndex)
	{
		if (ReverseRenderOrder)
		{
			return _renderNode.Count - 1 - childIndex;
		}
		return childIndex;
	}

	/// <summary>
	/// Given the specified index of a child widget, returns the index into which it should be inserted into the render list.
	/// </summary>
	private int GetInsertChildRenderIndex(int childIndex)
	{
		if (ReverseRenderOrder)
		{
			return _renderNode.Count - childIndex;
		}
		return childIndex;
	}

	/// <summary>
	/// Clears and rebuilds the visibility list from scratch using the ChildInfo.IsInVisibleChildrenList flag.
	/// </summary>
	private void RebuildVisibilityList()
	{
		_visibleChildren.Clear();
		for (int i = 0; i < _children.Count; i++)
		{
			TChild child = _children[i];
			ChildInfo info = _childInfos[child];
			if (info.IsInVisibleChildrenList)
			{
				_visibleChildren.Add(child);
			}
		}
	}

	/// <summary>
	/// Refreshes the visibility status of all children.
	/// </summary>
	private void RefreshAllVisibility()
	{
		foreach (ChildInfo info in _childInfos.Values)
		{
			RefreshVisibilityOf(info);
		}
	}

	/// <summary>
	/// Refreshes the visibility status of the specified child.
	/// </summary>
	private void RefreshVisibilityOf(ChildInfo info)
	{
		bool visible = info.Child.Status.IsSelfRenderingActive && (!CullChildren || !info.Child.HasIdentityTransform || ScreenToChildrenRect(_clipRect.ScreenRect).IntersectsWith(info.Child.LocalRect));
		info.RenderNodeToggle.IsEnabled = visible;
		if (visible == info.IsInVisibleChildrenList)
		{
			return;
		}
		if (visible)
		{
			int index = 0;
			for (int i = 0; i < _children.Count; i++)
			{
				TChild child = _children[i];
				if (child == info.Child || index >= _visibleChildren.Count)
				{
					_visibleChildren.Insert(index, info.Child);
					break;
				}
				if (child == _visibleChildren[index])
				{
					index++;
				}
			}
		}
		else
		{
			_visibleChildren.Remove(info.Child);
			info.Child.OnMouseLeftParent();
		}
		info.IsInVisibleChildrenList = visible;
	}

	/// <summary>
	/// Refreshes the clipper assigned to _renderNode.
	/// </summary>
	private void RefreshClipper()
	{
		if (ClipChildren)
		{
			_renderNode.Clipper = _clipRect.ScreenRect;
		}
		else
		{
			_renderNode.Clipper = null;
		}
	}

	/// <summary>
	/// Invalidates the desired width of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected virtual void InvalidateDesiredWidth()
	{
		_needsRefreshDesiredWidth = true;
		e_desiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invalidates the desired height of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected virtual void InvalidateDesiredHeight()
	{
		_needsRefreshDesiredHeight = true;
		e_desiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invalidates the contents bounds around the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected virtual void InvalidateContentsBounds()
	{
		if (!_needsRefreshContentsBounds)
		{
			_needsRefreshContentsBounds = true;
			e_contentsBoundsPotentiallyChanged?.Invoke(this, EventArgs.Empty);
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
		Rect bounds = new Rect(in Vector2.Zero, in Vector2.Zero);
		using (IEnumerator<TChild> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				TChild child = enumerator.Current;
				if (child.Status.SelfActive)
				{
					Rect? childDesiredRect = GetChildDesiredRect(child);
					if (childDesiredRect.HasValue)
					{
						bounds = Rect.BoundRects(in bounds, childDesiredRect.Value);
					}
				}
			}
		}
		return new Vector2(bounds.Width + ClipPadding.Left + ClipPadding.Right + BorderPadding.Left + BorderPadding.Right, bounds.Height + ClipPadding.Top + ClipPadding.Bottom + BorderPadding.Top + BorderPadding.Bottom);
	}

	/// <summary>
	/// Returns the desired screen-relative rect of the specified child for the purposes of calculating the desired size of this component.
	/// </summary>
	protected static Rect? GetChildDesiredRect(TChild child)
	{
		Rect childDesiredRect = child.LocalRect;
		if (child is Widget childWidget)
		{
			if (childWidget.AutoSize.IgnoreForParentAutoSize)
			{
				return null;
			}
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
	/// Should be called before the contents bounds are retrieved to make sure that they are up to date.
	/// </summary>
	private void RefreshContentsBounds()
	{
		if (_needsRefreshContentsBounds)
		{
			_contentsBounds = CalculateContentsBounds();
			_needsRefreshContentsBounds = false;
		}
	}

	/// <summary>
	/// Calculates and returns the contents rectangle bounding the children.
	/// </summary>
	protected virtual Rect CalculateContentsBounds()
	{
		Rect? bounds = null;
		using (IEnumerator<TChild> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				TChild child = enumerator.Current;
				if (child.Status.SelfActive)
				{
					bounds = (bounds.HasValue ? new Rect?(Rect.BoundRects(bounds.Value, child.LocalRect)) : new Rect?(child.LocalRect));
				}
			}
		}
		return bounds ?? Rect.Zero;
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
		if (ClipScreenRect.Contains(Root.UIMouseLocation))
		{
			IsMouseOver = true;
			bool reacted = false;
			_isProcessingMouseStayed = true;
			_visibleChildrenCopy.AddRange(_visibleChildren);
			if (ReverseRenderOrder)
			{
				for (int i = 0; i < _visibleChildrenCopy.Count; i++)
				{
					reacted = _visibleChildrenCopy[i].OnMouseInParent(childReacted | reacted) | reacted;
				}
			}
			else
			{
				for (int i2 = _visibleChildrenCopy.Count - 1; i2 >= 0; i2--)
				{
					reacted = _visibleChildrenCopy[i2].OnMouseInParent(childReacted | reacted) | reacted;
				}
			}
			childReacted |= reacted;
			_visibleChildrenCopy.Clear();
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
		if (IsMouseOver)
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
		using IEnumerator<TChild> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TChild child = enumerator.Current;
			child.OnUIScaleChanged(newScale);
		}
	}

	/// <summary>
	/// Sends OnMouseLeftParent events to all of the visible children.
	/// </summary>
	private void ProcessMouseLeft()
	{
		IsMouseOver = false;
		_visibleChildrenCopy.AddRange(_visibleChildren);
		for (int i = 0; i < _visibleChildrenCopy.Count; i++)
		{
			_visibleChildrenCopy[i].OnMouseLeftParent();
		}
		_visibleChildrenCopy.Clear();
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
		using (IEnumerator<TChild> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				TChild child = enumerator.Current;
				child.SetRootRecursive(widget.Root);
			}
		}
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
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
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
		using IEnumerator<TChild> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TChild child = enumerator.Current;
			child.SetRootRecursive(null);
		}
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
		using IEnumerator<TChild> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TChild child = enumerator.Current;
			child.SetRootRecursive(Widget.Root);
		}
	}

	/// <summary>
	/// Called when the pixel offset has changed.
	/// </summary>
	private void OnOffsetChanged(object? sender, ValueChangedEventArgs<Vector2>? e)
	{
		OnScreenRectChanged(null, null);
	}

	private void OnMaxScreenSizeChanged(object? sender, EventArgs e)
	{
		Vector2 maxSize = ClipPadding.ShrinkVector(RectProvider.MaxScreenSize);
		maxSize = BorderPadding.ShrinkVector(maxSize);
		_clientRect.MaxScreenSize = maxSize;
	}

	/// <summary>
	/// Called when the parent's screen rect is changed.
	/// </summary>
	private void OnScreenRectChanged(object? sender, RectEventArgs? e)
	{
		_suppressChildRectChanged = true;
		Rect r = ClipPadding.ShrinkRect(RectProvider.ScreenRect);
		Vector2 maxSize = ClipPadding.ShrinkVector(RectProvider.MaxScreenSize);
		_clipRect.ScreenRect = r;
		r = BorderPadding.ShrinkRect(r);
		maxSize = BorderPadding.ShrinkVector(maxSize);
		_clientRect.SetData(r, maxSize);
		if (OffsetProvider != null)
		{
			r.Location += OffsetProvider.Value;
		}
		_offsetClientRect.ScreenRect = r;
		_suppressChildRectChanged = false;
		RefreshAllVisibility();
		RefreshClipper();
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
		InvalidateContentsBounds();
	}

	/// <summary>
	/// Called when the screen rect of an individual child has changed.
	/// </summary>
	private void OnChildRectChanged(object? sender, RectEventArgs e)
	{
		if (!_suppressChildRectChanged)
		{
			ChildInfo info = _childInfos[(TChild)sender];
			RefreshVisibilityOf(info);
			InvalidateDesiredWidth();
			InvalidateDesiredHeight();
			InvalidateContentsBounds();
		}
	}

	/// <summary>
	/// Called when a child is activated or deactivated.
	/// </summary>
	private void OnChildActivatedOrDeactivated(object? sender, EventArgs e)
	{
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
		InvalidateContentsBounds();
	}

	/// <summary>
	/// Called when a child's rendering has been activated or deactivated.
	/// </summary>
	private void OnChildRenderingActivatedOrDeactivated(object? sender, EventArgs e)
	{
		ChildInfo info = _childInfos[(TChild)sender];
		RefreshVisibilityOf(info);
	}

	/// <summary>
	/// Called when a child either now has or no longer has an identity transform.
	/// </summary>
	private void OnChildHasIdentityTransformChanged(object? sender, EventArgs e)
	{
		ChildInfo info = _childInfos[(TChild)sender];
		RefreshVisibilityOf(info);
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
	/// Called when the widget's BeforeFrameDrawDescendants event is fired.
	/// </summary>
	private void OnWidgetBeforeFrameDraw(object? sender, EventArgs e)
	{
		e_beforeDraw?.Invoke(this, EventArgs.Empty);
		e_beforeDrawDescendants?.Invoke(this, EventArgs.Empty);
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
