using System;
using Halfling.Events;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is deselected.
/// </summary>
public class WidgetDeselectedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, ISelectionStateProvider> _getSelectionStateProvider;

	private readonly Action<Widget> _onDeselected;

	private ISelectionStateProvider? _selectionStateProvider;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetDeselectedTrigger that calls the specified delegate when the widget is deselected.
	/// </summary>
	/// <param name="getSelectionStateProvider">A method that, given a Widget, returns the ISelectionStateProvider component that this trigger should listen to.</param>
	public WidgetDeselectedTrigger(Func<Widget, ISelectionStateProvider> getSelectionStateProvider, Action<Widget> onDeselected)
	{
		if (getSelectionStateProvider == null)
		{
			throw new ArgumentNullException("getSelectionStateProvider");
		}
		if (onDeselected == null)
		{
			throw new ArgumentNullException("onDeselected");
		}
		_getSelectionStateProvider = getSelectionStateProvider;
		_onDeselected = onDeselected;
	}

	/// <summary>
	/// Creates a new WidgetDeselectedTrigger that calls the specified delegate when the widget is deselected.
	/// The returned trigger is pre-configured to assume that the attached widget is a SelectableButton or one of its subclasses.
	/// </summary>
	public static WidgetDeselectedTrigger ForSelectableButton(Action<SelectableButton> onDeselected)
	{
		if (onDeselected == null)
		{
			throw new ArgumentNullException("onDeselected");
		}
		return new WidgetDeselectedTrigger((Widget w) => ((SelectableButton)w).SelectionController, (Widget w) =>
		{
			onDeselected((SelectableButton)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetDeselectedTrigger that calls the specified delegate when the widget is activated.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToggleButton or one of its subclasses.
	/// </summary>
	public static WidgetDeselectedTrigger ForCheckButton(Action<ToggleButton> onDeselected)
	{
		if (onDeselected == null)
		{
			throw new ArgumentNullException("onDeselected");
		}
		return new WidgetDeselectedTrigger((Widget w) => ((ToggleButton)w).SelectionController, (Widget w) =>
		{
			onDeselected((ToggleButton)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetDeselectedTrigger that calls the specified delegate when the widget is activated.
	/// The returned trigger is pre-configured to assume that the attached widget is a ListItem or one of its subclasses.
	/// </summary>
	public static WidgetDeselectedTrigger ForListItem(Action<ListItem> onDeselected)
	{
		if (onDeselected == null)
		{
			throw new ArgumentNullException("onDeselected");
		}
		return new WidgetDeselectedTrigger((Widget w) => ((ListItem)w).SelectionController, (Widget w) =>
		{
			onDeselected((ListItem)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetDeselectedTrigger(_getSelectionStateProvider, _onDeselected);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_selectionStateProvider = _getSelectionStateProvider(widget);
		_selectionStateProvider.Deselected += OnWidgetDeselected;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_selectionStateProvider.Deselected -= OnWidgetDeselected;
		_selectionStateProvider = null;
	}

	/// <summary>
	/// Called when the widget is deselected.
	/// </summary>
	private void OnWidgetDeselected(object? sender, EventArgs e)
	{
		_onDeselected(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
