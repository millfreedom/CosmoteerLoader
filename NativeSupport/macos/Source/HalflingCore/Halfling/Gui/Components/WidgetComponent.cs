using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui.Components;

/// <summary>
/// Base class for feature-specific components that can be attached to widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public abstract class WidgetComponent : IActiveStateToggled
{
	private const float SIGNIFICANT_CHANGE_DELTA = 0.001f;

	internal Widget? _widget;

	private bool _widgetIsActive;

	protected internal readonly InternalNode _renderNode = new InternalNode();

	private LinkedList<(Action Callback, int CallOrder)>? _preActiveGuiDrawCallbacks;

	private LinkedList<(Action Callback, int CallOrder)>? _preGuiDrawCallbacks;

	private LinkedList<(Action Callback, int CallOrder)>? _preActiveGuiInputCallbacks;

	private LinkedList<(Action Callback, int CallOrder)>? _preGuiInputCallbacks;

	private LinkedList<(Action Callback, int CallOrder)>? _preActiveGuiInputOrDrawCallbacks;

	private LinkedList<(Action Callback, int CallOrder)>? _preGuiInputOrDrawCallbacks;

	/// <summary>
	/// Gets whether this component is currently activated, which is only true
	/// if its SelfActive property is true, it has a widget, and its widget's IsActive property is true.
	/// </summary>
	[MemberNotNullWhen(true, new string[] { "Widget", "Root" })]
	public bool IsActive
	{
		[MemberNotNullWhen(true, new string[] { "Widget", "Root" })]
		get
		{
			if (_widgetIsActive)
			{
				return SelfActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether this component is active. This component's IsActive property
	/// will only be true if its SelfActive property is true, it has a widget,
	/// and its widget's IsActive property is true.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Alias = "Active")]
	public bool SelfActive
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			_renderNode.IsEnabled = value;
			if (value)
			{
				OnComponentActiveBecomesTrue();
			}
			if (_widgetIsActive)
			{
				if (value)
				{
					InvokeActivated();
				}
				else
				{
					InvokeDeactivated();
				}
			}
			if (value)
			{
				SelfActivated?.Invoke(this, EventArgs.Empty);
			}
			else
			{
				SelfDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets whether this object is active.
	/// </summary>
	bool IActiveStateToggled.Active
	{
		get
		{
			return SelfActive;
		}
		set
		{
			SelfActive = value;
		}
	}

	/// <summary>
	/// Gets or sets the widget to which this component is attached.
	/// </summary>
	public Widget? Widget
	{
		get
		{
			return _widget;
		}
		set
		{
			if (_widget != value)
			{
				_widget?.Components.Remove(this);
				value?.Components.Add(this);
			}
		}
	}

	/// <summary>
	/// If this component is attached to a widget, gets the root of the entire GUI, if any.
	/// Otherwise returns null.
	/// </summary>
	public IGuiRoot? Root => Widget?.Root;

	/// <summary>
	/// Invoked when this component is about to be attached to a widget.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? Attaching;

	/// <summary>
	/// Invoked when this component has been attached to a widget.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? Attached;

	/// <summary>
	/// Invoked when this component is about to be detached from a widget.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? Detaching;

	/// <summary>
	/// Invoked when this component has been detached from a widget.
	/// </summary>
	public event EventHandler<WidgetEventArgs>? Detached;

	/// <summary>
	/// Invoked when this component's IsActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? Activated;

	/// <summary>
	/// Invoked when this component's IsActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated;

	/// <summary>
	/// Invoked when this component's SelfActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfActivated;

	/// <summary>
	/// Invoked when this component's SelfActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfDeactivated;

	/// <summary>
	/// Initializes a new WidgetComponent.
	/// </summary>
	protected WidgetComponent()
	{
		_renderNode.Name = GetType().Name;
	}

	/// <summary>
	/// Copies settings from the specified WidgetComponent.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetComponent other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		SelfActive = other.SelfActive;
	}

	/// <summary>
	/// Returns the Widgets that are "chained" to this WidgetComponent, such as its children or drop target.
	/// This method should *not* return Widgets recursively.
	/// </summary>
	protected internal virtual IEnumerable<Widget> GetChainedWidgets()
	{
		return Enumerable.Empty<Widget>();
	}

	/// <summary>
	/// Returns all of the widgets underneath the specified UI-relative point.
	/// </summary>
	/// <param name="inputActiveOnly">If true, only those widgets that are input-active will be returned.</param>
	/// <param name="frontOccludesBack">If true, widgets will block other widgets underneath from being returned.</param>
	/// <param name="condition">If not null, only those widgets satisfying this condition will be returned.</param>
	protected internal virtual IEnumerable<Widget> GetWidgetsUnderPoint(Vector2 uiPoint, bool inputActiveOnly = false, bool frontOccludesBack = false, Predicate<Widget>? condition = null)
	{
		return Enumerable.Empty<Widget>();
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal virtual bool OnMouseEntered(ref bool childReacted)
	{
		return false;
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal virtual bool OnMouseStayed(ref bool childReacted)
	{
		return false;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal virtual void OnMouseLeft()
	{
	}

	/// <summary>
	/// Called when the UI scale of the gui has changed.
	/// </summary>
	protected internal virtual void OnUIScaleChanged(float newScale)
	{
	}

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// Once deactivated, this method will be called every frame until all such methods of all components return false.
	/// </summary>
	protected internal virtual bool ShouldForceWidgetRenderingWhenInactive()
	{
		return false;
	}

	/// <summary>
	/// Before the next GUI-level draw operation while this component is active, calls the specified callback delegate.
	/// </summary>
	/// <param name="onlyWhenActive">If true, the callback will only be made when this component is active. If it is not active, then the callback will be called the next time it becomes active.</param>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	protected void AddOneTimePreGuiDrawCallback(Action callback, bool onlyWhenActive, int callOrder = 0)
	{
		if (onlyWhenActive)
		{
			AddToList(ref _preActiveGuiDrawCallbacks, (callback, callOrder));
			AddOneTimeActiveOnlyPreGuiDrawCallbackToRoot(callback, callOrder);
		}
		else
		{
			AddToList(ref _preGuiDrawCallbacks, (callback, callOrder));
			AddOneTimePreGuiDrawCallbackToRoot(callback, callOrder);
		}
	}

	/// <summary>
	/// Adds the specified pre-draw callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimeActiveOnlyPreGuiDrawCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreDrawCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root)
			{
				if (!IsActive)
				{
					if (!SelfActive)
					{
						return;
					}
					Widget widget = Widget;
					if (widget == null || !widget.IsRenderingActive)
					{
						return;
					}
				}
				if (_preActiveGuiDrawCallbacks != null && _preActiveGuiDrawCallbacks.Remove((callback, callOrder)))
				{
					callback();
				}
			}
		}
	}

	/// <summary>
	/// Adds the specified pre-draw callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimePreGuiDrawCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreDrawCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root && _preGuiDrawCallbacks != null && _preGuiDrawCallbacks.Remove((callback, callOrder)))
			{
				callback();
			}
		}
	}

	/// <summary>
	/// Before the next GUI-level input operation while this component is active, calls the specified callback delegate.
	/// </summary>
	/// <param name="onlyWhenActive">If true, the callback will only be made when this component is active. If it is not active, then the callback will be called the next time it becomes active.</param>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	protected void AddOneTimePreGuiInputCallback(Action callback, bool onlyWhenActive, int callOrder = 0)
	{
		if (onlyWhenActive)
		{
			AddToList(ref _preActiveGuiInputCallbacks, (callback, callOrder));
			AddOneTimeActiveOnlyPreGuiInputCallbackToRoot(callback, callOrder);
		}
		else
		{
			AddToList(ref _preGuiInputCallbacks, (callback, callOrder));
			AddOneTimePreGuiInputCallbackToRoot(callback, callOrder);
		}
	}

	/// <summary>
	/// Adds the specified pre-input callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimeActiveOnlyPreGuiInputCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreInputCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root && IsActive && _preActiveGuiInputCallbacks != null && _preActiveGuiInputCallbacks.Remove((callback, callOrder)))
			{
				callback();
			}
		}
	}

	/// <summary>
	/// Adds the specified pre-input callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimePreGuiInputCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreInputCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root && _preGuiInputCallbacks != null && _preGuiInputCallbacks.Remove((callback, callOrder)))
			{
				callback();
			}
		}
	}

	/// <summary>
	/// Before the next GUI-level input or draw operation (whichever happens first) while this component is active, calls the specified callback delegate.
	/// </summary>
	/// <param name="onlyWhenActive">If true, the callback will only be made when this component is active. If it is not active, then the callback will be called the next time it becomes active.</param>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	protected void AddOneTimePreGuiInputOrDrawCallback(Action callback, bool onlyWhenActive, int callOrder = 0)
	{
		if (onlyWhenActive)
		{
			AddToList(ref _preActiveGuiInputOrDrawCallbacks, (callback, callOrder));
			AddOneTimeActiveOnlyPreGuiInputOrDrawCallbackToRoot(callback, callOrder);
		}
		else
		{
			AddToList(ref _preGuiInputOrDrawCallbacks, (callback, callOrder));
			AddOneTimePreGuiInputOrDrawCallbackToRoot(callback, callOrder);
		}
	}

	/// <summary>
	/// Adds the specified pre-input-or-draw callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimeActiveOnlyPreGuiInputOrDrawCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreInputOrDrawCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root)
			{
				if (!IsActive)
				{
					if (!SelfActive)
					{
						return;
					}
					Widget widget = Widget;
					if (widget == null || !widget.IsRenderingActive)
					{
						return;
					}
				}
				if (_preActiveGuiInputOrDrawCallbacks != null && _preActiveGuiInputOrDrawCallbacks.Remove((callback, callOrder)))
				{
					callback();
				}
			}
		}
	}

	/// <summary>
	/// Adds the specified pre-input-or-draw callback to the GUI root.
	/// </summary>
	/// <param name="callOrder">Callbacks with a higher callOrder will be called after callbacks with a lower callOrder.</param>
	private void AddOneTimePreGuiInputOrDrawCallbackToRoot(Action callback, int callOrder)
	{
		Root?.AddOneTimePreInputOrDrawCallback(_ActualCallback, callOrder);
		void _ActualCallback(IGuiRoot root)
		{
			if (root == Root && _preGuiInputOrDrawCallbacks != null && _preGuiInputOrDrawCallbacks.Remove((callback, callOrder)))
			{
				callback();
			}
		}
	}

	/// <summary>
	/// Called when this component was attached to a widget.
	/// </summary>
	private void OnAttached()
	{
		Widget.RootChanged += OnRootChanged;
		OnRootChanged(null, null);
		OnComponentAttached(Widget);
		Widget.Activated += OnWidgetActivated;
		Widget.Deactivated += OnWidgetDeactivated;
		_widgetIsActive = Widget.IsActive;
		if (_widgetIsActive && SelfActive)
		{
			InvokeActivated();
		}
	}

	/// <summary>
	/// Called when this component is about to be detached from a widget.
	/// </summary>
	private void OnDetaching()
	{
		Widget.RootChanged -= OnRootChanged;
		Widget.Activated -= OnWidgetActivated;
		Widget.Deactivated -= OnWidgetDeactivated;
		OnComponentDetaching(Widget);
		if (_widgetIsActive)
		{
			_widgetIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when the attached widget's root has changed.
	/// </summary>
	private void OnRootChanged(object? sender, EventArgs? e)
	{
		if (_preGuiDrawCallbacks != null)
		{
			foreach (var (callback, order) in _preGuiDrawCallbacks)
			{
				AddOneTimePreGuiDrawCallbackToRoot(callback, order);
			}
		}
		if (_preGuiInputCallbacks != null)
		{
			foreach (var (callback2, order2) in _preGuiInputCallbacks)
			{
				AddOneTimePreGuiInputCallbackToRoot(callback2, order2);
			}
		}
		if (_preGuiInputOrDrawCallbacks == null)
		{
			return;
		}
		foreach (var (callback3, order3) in _preGuiInputOrDrawCallbacks)
		{
			AddOneTimePreGuiInputOrDrawCallbackToRoot(callback3, order3);
		}
	}

	/// <summary>
	/// Called when the attached widget has become activated.
	/// </summary>
	private void OnWidgetActivated(object? sender, EventArgs e)
	{
		if (!_widgetIsActive)
		{
			_widgetIsActive = true;
			if (SelfActive)
			{
				InvokeActivated();
			}
		}
	}

	/// <summary>
	/// Called when the attached widget has become deactivated.
	/// </summary>
	private void OnWidgetDeactivated(object? sender, EventArgs e)
	{
		if (_widgetIsActive)
		{
			_widgetIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	private void OnActivated()
	{
		if (_preActiveGuiDrawCallbacks != null)
		{
			foreach (var (callback, order) in _preActiveGuiDrawCallbacks)
			{
				AddOneTimeActiveOnlyPreGuiDrawCallbackToRoot(callback, order);
			}
		}
		if (_preActiveGuiInputCallbacks != null)
		{
			foreach (var (callback2, order2) in _preActiveGuiInputCallbacks)
			{
				AddOneTimeActiveOnlyPreGuiInputCallbackToRoot(callback2, order2);
			}
		}
		if (_preActiveGuiInputOrDrawCallbacks != null)
		{
			foreach (var (callback3, order3) in _preActiveGuiInputOrDrawCallbacks)
			{
				AddOneTimeActiveOnlyPreGuiInputOrDrawCallbackToRoot(callback3, order3);
			}
		}
		OnComponentActivated();
	}

	/// <summary>
	/// Need this method to add callbacks if we're rendering but the parent widget isn't actually active.
	/// </summary>
	private void OnComponentActiveBecomesTrue()
	{
		if (IsActive)
		{
			return;
		}
		Widget widget = Widget;
		if (widget == null || !widget.IsRenderingActive)
		{
			return;
		}
		if (_preActiveGuiDrawCallbacks != null)
		{
			foreach (var (callback, order) in _preActiveGuiDrawCallbacks)
			{
				AddOneTimeActiveOnlyPreGuiDrawCallbackToRoot(callback, order);
			}
		}
		if (_preActiveGuiInputOrDrawCallbacks == null)
		{
			return;
		}
		foreach (var (callback2, order2) in _preActiveGuiInputOrDrawCallbacks)
		{
			AddOneTimeActiveOnlyPreGuiInputOrDrawCallbackToRoot(callback2, order2);
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	private void OnDeactivated()
	{
		if (Widget.IsMouseOver)
		{
			OnMouseLeft();
		}
		OnComponentDeactivated();
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be attached to a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected virtual void OnComponentAttaching(Widget widget)
	{
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentAttached(Widget widget)
	{
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected virtual void OnComponentDetaching(Widget widget)
	{
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDetached(Widget widget)
	{
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentActivated()
	{
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDeactivated()
	{
	}

	/// <summary>
	/// Adds the specified value to the specified list, creating the list if it is not already created.
	/// </summary>
	private static void AddToList<T>(ref LinkedList<T>? list, T value)
	{
		if (list == null)
		{
			list = new LinkedList<T>();
		}
		list.AddLast(value);
	}

	/// <summary>
	/// Returns whether the difference between the specified old and new values is significant enough to
	/// invoke an expensive recomputation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected static bool IsSignificantChange(float oldValue, float newValue)
	{
		if (float.IsNaN(oldValue) == float.IsNaN(newValue))
		{
			return Mathx.Abs(oldValue - newValue) > 0.001f;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the difference between the specified old and new values is significant enough to
	/// invoke an expensive recomputation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected static bool IsSignificantChange(float? oldValue, float? newValue)
	{
		if (oldValue.HasValue)
		{
			float ov = oldValue.GetValueOrDefault();
			if (newValue.HasValue)
			{
				float nv = newValue.GetValueOrDefault();
				return IsSignificantChange(ov, nv);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the difference between the specified old and new values is significant enough to
	/// invoke an expensive recomputation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected static bool IsSignificantChange(Vector2? oldValue, Vector2? newValue)
	{
		if (oldValue.HasValue)
		{
			Vector2 ov = oldValue.GetValueOrDefault();
			if (newValue.HasValue)
			{
				Vector2 nv = newValue.GetValueOrDefault();
				if (!IsSignificantChange(ov.X, nv.X))
				{
					return IsSignificantChange(ov.Y, nv.Y);
				}
				return true;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the difference between the specified old and new values is significant enough to
	/// invoke an expensive recomputation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected static bool IsSignificantChange(Rect? oldValue, Rect? newValue)
	{
		if (oldValue.HasValue)
		{
			Rect ov = oldValue.GetValueOrDefault();
			if (newValue.HasValue)
			{
				Rect nv = newValue.GetValueOrDefault();
				if (!IsSignificantChange(ov.X, nv.X) && !IsSignificantChange(ov.Y, nv.Y) && !IsSignificantChange(ov.Width, nv.Width))
				{
					return IsSignificantChange(ov.Height, nv.Height);
				}
				return true;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Invokes the Attaching event.
	/// </summary>
	internal void InvokeAttaching(Widget widget)
	{
		Attaching?.Invoke(this, new WidgetEventArgs(widget));
		OnComponentAttaching(widget);
	}

	/// <summary>
	/// Invokes the Attached event.
	/// </summary>
	internal void InvokeAttached(Widget widget)
	{
		OnAttached();
		Attached?.Invoke(this, new WidgetEventArgs(widget));
	}

	/// <summary>
	/// Invokes the Detaching event.
	/// </summary>
	internal void InvokeDetaching(Widget widget)
	{
		Detaching?.Invoke(this, new WidgetEventArgs(widget));
		OnDetaching();
	}

	/// <summary>
	/// Invokes the Detached event.
	/// </summary>
	internal void InvokeDetached(Widget widget)
	{
		OnComponentDetached(widget);
		Detached?.Invoke(this, new WidgetEventArgs(widget));
	}

	/// <summary>
	/// Invokes the Activated event.
	/// </summary>
	private void InvokeActivated()
	{
		OnActivated();
		Activated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Deactivated event.
	/// </summary>
	private void InvokeDeactivated()
	{
		OnDeactivated();
		Deactivated?.Invoke(this, EventArgs.Empty);
	}
}
