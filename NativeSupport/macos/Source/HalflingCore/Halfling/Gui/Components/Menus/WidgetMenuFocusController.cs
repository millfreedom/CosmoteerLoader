using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Focus;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Menus;

/// <summary>
/// Extends the WidgetFocusController to automatically handle defocusing of menu widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetMenuFocusController : WidgetMouseFocusController, IClickableMenuItem
{
	private readonly FocusedWidgetManager _childFocusedWidgetManager = new FocusedWidgetManager();

	private readonly Dictionary<WidgetMenuFocusController, IFocusedWidgetManager> _oldFocusedWidgetManagers = new Dictionary<WidgetMenuFocusController, IFocusedWidgetManager>();

	private WidgetChildren<Widget> p_managedChildren;

	/// <summary>
	/// Gets or sets the WidgetChildren collection containing the children whose focus should be managed by this WidgetMenuFocusController.
	/// </summary>
	public WidgetChildren<Widget> ManagedChildren
	{
		get
		{
			return p_managedChildren;
		}
		[MemberNotNull("p_managedChildren")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_managedChildren)
			{
				if (p_managedChildren != null && IsActive)
				{
					UnsubscribeFromChildren();
				}
				p_managedChildren = value;
				if (IsActive)
				{
					SubscribeToChildren();
				}
			}
		}
	}

	/// <summary>
	/// Will be invoked when a menu item somewhere down the menu hierarchy has been clicked.
	/// </summary>
	public event EventHandler<EventArgs>? MenuItemClicked;

	/// <summary>
	/// Creates a new WidgetMenuFocusController.
	/// </summary>
	/// <param name="focusManager">The IFocusedWidgetManager that tracks which Widget is currently focused.</param>
	public WidgetMenuFocusController(IFocusedWidgetManager focusManager, WidgetChildren<Widget> managedChildren)
		: base(focusManager)
	{
		if (managedChildren == null)
		{
			throw new ArgumentNullException("managedChildren");
		}
		ManagedChildren = managedChildren;
		Defocused += OnDefocused;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		SubscribeToChildren();
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		UnsubscribeFromChildren();
		RelinquishFocus();
	}

	/// <summary>
	/// Subscribes to needed events in all children.
	/// </summary>
	private void SubscribeToChildren()
	{
		ManagedChildren.ChildAdded += OnChildAdded;
		ManagedChildren.ChildRemoved += OnChildRemoved;
		foreach (Widget child in ManagedChildren)
		{
			SubscribeTo(child);
		}
	}

	/// <summary>
	/// Unsubscribes from needed events in all children.
	/// </summary>
	private void UnsubscribeFromChildren()
	{
		ManagedChildren.ChildAdded -= OnChildAdded;
		ManagedChildren.ChildRemoved -= OnChildRemoved;
		foreach (Widget child in ManagedChildren)
		{
			UnsubscribeFrom(child);
		}
	}

	/// <summary>
	/// Called when a child has been added to the managed children.
	/// </summary>
	private void OnChildAdded(object? sender, ChildEventArgs<Widget> e)
	{
		SubscribeTo(e.Child);
	}

	/// <summary>
	/// Called when a child has been removed from the managed children.
	/// </summary>
	private void OnChildRemoved(object? sender, ChildEventArgs<Widget> e)
	{
		UnsubscribeFrom(e.Child);
	}

	/// <summary>
	/// Subscribes to needed events in the specified child.
	/// </summary>
	private void SubscribeTo(Widget child)
	{
		child.MouseEntered += OnChildMouseEntered;
		foreach (WidgetMenuFocusController wmfc in child.Components.GetAll<WidgetMenuFocusController>())
		{
			_oldFocusedWidgetManagers.Add(wmfc, wmfc.FocusManager);
			wmfc.FocusManager = _childFocusedWidgetManager;
		}
		if (child is IClickableMenuItem cmi)
		{
			cmi.MenuItemClicked += OnChildMenuItemClicked;
		}
	}

	/// <summary>
	/// Unsubscribed from needed events in the specified child.
	/// </summary>
	private void UnsubscribeFrom(Widget child)
	{
		child.MouseEntered -= OnChildMouseEntered;
		foreach (WidgetMenuFocusController wmfc in child.Components.GetAll<WidgetMenuFocusController>())
		{
			wmfc.FocusManager = _oldFocusedWidgetManagers[wmfc];
			_oldFocusedWidgetManagers.Remove(wmfc);
		}
		if (child is IClickableMenuItem cmi)
		{
			cmi.MenuItemClicked -= OnChildMenuItemClicked;
		}
	}

	/// <summary>
	/// Called when we have become defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		_childFocusedWidgetManager.RelinquishFocus();
	}

	/// <summary>
	/// Called when the mouse enters one of the children.
	/// </summary>
	private void OnChildMouseEntered(object? sender, EventArgs e)
	{
		Widget child = (Widget)sender;
		if (_childFocusedWidgetManager.FocusedWidget != child)
		{
			_childFocusedWidgetManager.RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when a child menu item somewhere down the hierarchy has been clicked.
	/// </summary>
	private void OnChildMenuItemClicked(object? sender, EventArgs e)
	{
		RelinquishFocus();
		MenuItemClicked?.Invoke(this, EventArgs.Empty);
	}
}
