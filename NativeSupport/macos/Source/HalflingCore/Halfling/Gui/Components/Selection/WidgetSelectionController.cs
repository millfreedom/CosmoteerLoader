using System;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Selection;

/// <summary>
/// A widget component that tracks and controls the selection state of a Widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSelectionController : WidgetComponent, ISelectionStateProvider
{
	private ISelectionManager? p_selectionManager;

	/// <summary>
	/// Gets whether the attached Widget is currently selected.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsSelected
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					Selected?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					Deselected?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
	/// If null, then the selection state of the Widget will be managed by this component.
	/// </summary>
	public ISelectionManager? SelectionManager
	{
		get
		{
			return p_selectionManager;
		}
		set
		{
			if (value == p_selectionManager)
			{
				return;
			}
			if (p_selectionManager != null)
			{
				WeakEventHandler.Unsubscribe<ISelectionManager, WidgetEventArgs>(p_selectionManager, "WidgetSelected", OnManagerSelectedOrDeselectedWidget);
				WeakEventHandler.Unsubscribe<ISelectionManager, WidgetEventArgs>(p_selectionManager, "WidgetDeselected", OnManagerSelectedOrDeselectedWidget);
			}
			p_selectionManager = value;
			if (p_selectionManager != null)
			{
				WeakEventHandler.Subscribe<ISelectionManager, WidgetEventArgs>(p_selectionManager, "WidgetSelected", OnManagerSelectedOrDeselectedWidget);
				WeakEventHandler.Subscribe<ISelectionManager, WidgetEventArgs>(p_selectionManager, "WidgetDeselected", OnManagerSelectedOrDeselectedWidget);
				if (Widget != null)
				{
					IsSelected = p_selectionManager.IsWidgetSelected(Widget);
				}
				else
				{
					IsSelected = false;
				}
			}
			else
			{
				IsSelected = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the attached widget will be automatically deselected when it is deactivated or its input is deactivated.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DeselectWhenDeactivated { get; set; }

	/// <summary>
	/// Invoked when the attached Widget has been selected.
	/// </summary>
	public event EventHandler<EventArgs>? Selected;

	/// <summary>
	/// Invoked when the attached Widget has been deselected.
	/// </summary>
	public event EventHandler<EventArgs>? Deselected;

	/// <summary>
	/// Invoked when the attached Widget is either selected or deselected.
	/// </summary>
	public event EventHandler<EventArgs> SelectionChanged
	{
		add
		{
			Selected += value;
			Deselected += value;
		}
		remove
		{
			Selected -= value;
			Deselected -= value;
		}
	}

	/// <summary>
	/// Copies settings from the specified WidgetSelectionController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSelectionController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DeselectWhenDeactivated = other.DeselectWhenDeactivated;
	}

	/// <summary>
	/// Attempts to select the attached Widget.
	/// </summary>
	/// <returns>Whether the attached Widget is now selected.</returns>
	public bool AttemptToSelect()
	{
		if (SelectionManager != null)
		{
			if (Widget != null)
			{
				return SelectionManager.AttemptToSelect(Widget);
			}
			return false;
		}
		IsSelected = true;
		return true;
	}

	/// <summary>
	/// Attempts to deselect the attached Widget.
	/// </summary>
	/// <returns>Whether the attached Widget is now deselected.</returns>
	public bool AttemptToDeselect()
	{
		if (SelectionManager != null)
		{
			if (Widget != null)
			{
				return SelectionManager.AttemptToDeselect(Widget);
			}
			return true;
		}
		IsSelected = false;
		return true;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		if (SelectionManager != null)
		{
			IsSelected = SelectionManager.IsWidgetSelected(widget);
		}
		widget.Deactivated += OnWidgetDeactivated;
		widget.InputDeactivated += OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		if (SelectionManager != null)
		{
			IsSelected = false;
		}
		widget.Deactivated -= OnWidgetDeactivated;
		widget.InputDeactivated -= OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when the selection manager has selected or deselected a widget.
	/// </summary>
	private void OnManagerSelectedOrDeselectedWidget(object? sender, WidgetEventArgs e)
	{
		if (Widget != null && e.Widget == Widget)
		{
			IsSelected = SelectionManager.IsWidgetSelected(Widget);
		}
	}

	/// <summary>
	/// Called when the attached widget has been deactivated.
	/// </summary>
	private void OnWidgetDeactivated(object? sender, EventArgs e)
	{
		if (SelfActive && DeselectWhenDeactivated)
		{
			if (SelectionManager != null)
			{
				SelectionManager.DeselectWidget(Widget);
			}
			else
			{
				IsSelected = false;
			}
		}
	}
}
