using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Gui.Components.Focus;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Droppers;

/// <summary>
/// Controls the visibility of another Widget based on the current focus state and position of the attached Widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDropTargetController : WidgetComponent
{
	private IFocusStateProvider p_focusStateProvider;

	/// <summary>
	/// Gets or sets the Widget whose visibility and position are controlled by this component.
	/// </summary>
	public Widget? DropTarget
	{
		get;
		set
		{
			if (value != field)
			{
				if (IsShowingTarget)
				{
					HideTarget();
					field.SelfActive = true;
				}
				if (field != null && AutoParentTargetToRoot)
				{
					UnparentDropTargetFromItsRoot();
				}
				Widget old = field;
				field = value;
				DropTargetChanged?.Invoke(this, new ValueChangedEventArgs<Widget>(old, field));
				if (field != null && AutoParentTargetToRoot)
				{
					ParentDropTargetToCurrentRoot();
				}
				if (IsShowingTarget)
				{
					ShowTarget();
				}
				else if (field != null)
				{
					field.SelfActive = false;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the IFocusStateProvider that determines when the DropTarget will be shown.
	/// </summary>
	public IFocusStateProvider FocusStateProvider
	{
		get
		{
			return p_focusStateProvider;
		}
		[MemberNotNull("p_focusStateProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value == p_focusStateProvider)
			{
				return;
			}
			if (p_focusStateProvider != null)
			{
				WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(p_focusStateProvider, "Focused", OnFocused);
				WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(p_focusStateProvider, "Defocused", OnDefocused);
			}
			bool wasShowing = IsShowingTarget;
			p_focusStateProvider = value;
			bool isShowing = IsShowingTarget;
			WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(p_focusStateProvider, "Focused", OnFocused);
			WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(p_focusStateProvider, "Defocused", OnDefocused);
			if (wasShowing != isShowing)
			{
				if (wasShowing)
				{
					HideTarget();
				}
				else
				{
					ShowTarget();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the DropTarget should be automatically parented to the attached Widget's GuiRoot as a drop target.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoParentTargetToRoot
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					ParentDropTargetToCurrentRoot();
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets whether the DropTarget is currently being shown.
	/// </summary>
	public bool IsShowingTarget
	{
		get
		{
			if (DropTarget != null && IsActive)
			{
				return FocusStateProvider.IsFocused;
			}
			return false;
		}
	}

	/// <summary>
	/// Invoked when the DropTarget property has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<Widget?>>? DropTargetChanged;

	/// <summary>
	/// Invoked when the DropTarget has been shown.
	/// </summary>
	public event EventHandler<EventArgs>? TargetShown;

	/// <summary>
	/// Invoked when the DropTarget has been hidden.
	/// </summary>
	public event EventHandler<EventArgs>? TargetHidden;

	/// <summary>
	/// Creates a new WidgetDropTargetController.
	/// </summary>
	/// <param name="focusStateProvider">The IFocusStateProvider that determines when the DropTarget will be shown.</param>
	public WidgetDropTargetController(IFocusStateProvider focusStateProvider)
	{
		if (focusStateProvider == null)
		{
			throw new ArgumentNullException("focusStateProvider");
		}
		FocusStateProvider = focusStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetDropTargetController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetDropTargetController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		AutoParentTargetToRoot = other.AutoParentTargetToRoot;
	}

	/// <summary>
	/// Returns the Widgets that are "chained" to this WidgetComponent, such as its children or drop target.
	/// This method should *not* return Widgets recursively.
	/// </summary>
	protected internal override IEnumerable<Widget> GetChainedWidgets()
	{
		if (DropTarget != null)
		{
			yield return DropTarget;
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (DropTarget != null && FocusStateProvider.IsFocused)
		{
			ShowTarget();
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (DropTarget != null && FocusStateProvider.IsFocused)
		{
			HideTarget();
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		Widget.RootChanged += OnRootChanged;
		if (AutoParentTargetToRoot)
		{
			ParentDropTargetToCurrentRoot();
		}
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		Widget.RootChanged -= OnRootChanged;
		if (AutoParentTargetToRoot)
		{
			UnparentDropTargetFromItsRoot();
		}
	}

	/// <summary>
	/// Called when the attached Widget's GuiRoot has changed.
	/// </summary>
	private void OnRootChanged(object? sender, EventArgs e)
	{
		if (AutoParentTargetToRoot)
		{
			UnparentDropTargetFromItsRoot();
			ParentDropTargetToCurrentRoot();
		}
	}

	/// <summary>
	/// Removes the DropTarget from its root's list of drop targets.
	/// </summary>
	private void UnparentDropTargetFromItsRoot()
	{
		DropTarget?.Root?.RemoveDropTarget(DropTarget);
	}

	/// <summary>
	/// Adds the Droptarget to the current root's list of drop targets.
	/// </summary>
	private void ParentDropTargetToCurrentRoot()
	{
		if (DropTarget != null)
		{
			Root?.AddDropTarget(DropTarget);
		}
	}

	/// <summary>
	/// Called when the attached widget has become focused.
	/// </summary>
	private void OnFocused(object? sender, EventArgs e)
	{
		if (IsActive)
		{
			ShowTarget();
		}
	}

	/// <summary>
	/// Called when the attached widget has become defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		if (IsActive)
		{
			HideTarget();
		}
	}

	/// <summary>
	/// Shows the drop target and refreshes its position.
	/// </summary>
	private void ShowTarget()
	{
		if (DropTarget != null)
		{
			DropTarget.SelfActive = true;
			TargetShown?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Hides the drop target.
	/// </summary>
	private void HideTarget()
	{
		if (DropTarget != null)
		{
			DropTarget.SelfActive = false;
			TargetHidden?.Invoke(this, EventArgs.Empty);
		}
	}
}
