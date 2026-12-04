using System;
using Halfling.Events;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is selected.
/// </summary>
public class WidgetSelectedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, ISelectionStateProvider> _getSelectionStateProvider;

	private readonly Action<Widget> _onSelected;

	private ISelectionStateProvider? _selectionStateProvider;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetSelectedTrigger that calls the specified delegate when the widget is selected.
	/// </summary>
	/// <param name="getSelectionStateProvider">A method that, given a Widget, returns the ISelectionStateProvider component that this trigger should listen to.</param>
	public WidgetSelectedTrigger(Func<Widget, ISelectionStateProvider> getSelectionStateProvider, Action<Widget> onSelected)
	{
		if (getSelectionStateProvider == null)
		{
			throw new ArgumentNullException("getSelectionStateProvider");
		}
		if (onSelected == null)
		{
			throw new ArgumentNullException("onSelected");
		}
		_getSelectionStateProvider = getSelectionStateProvider;
		_onSelected = onSelected;
	}

	/// <summary>
	/// Creates a new WidgetSelectedTrigger that calls the specified delegate when the widget is selected.
	/// The returned trigger is pre-configured to assume that the attached widget is a SelectableButton or one of its subclasses.
	/// </summary>
	public static WidgetSelectedTrigger ForSelectableButton(Action<SelectableButton> onSelected)
	{
		if (onSelected == null)
		{
			throw new ArgumentNullException("onSelected");
		}
		return new WidgetSelectedTrigger((Widget w) => ((SelectableButton)w).SelectionController, (Widget w) =>
		{
			onSelected((SelectableButton)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetSelectedTrigger that calls the specified delegate when the widget is selected.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToggleButton or one of its subclasses.
	/// </summary>
	public static WidgetSelectedTrigger ForCheckButton(Action<ToggleButton> onSelected)
	{
		if (onSelected == null)
		{
			throw new ArgumentNullException("onSelected");
		}
		return new WidgetSelectedTrigger((Widget w) => ((ToggleButton)w).SelectionController, (Widget w) =>
		{
			onSelected((ToggleButton)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetSelectedTrigger that calls the specified delegate when the widget is selected.
	/// The returned trigger is pre-configured to assume that the attached widget is a ListItem or one of its subclasses.
	/// </summary>
	public static WidgetSelectedTrigger ForListItem(Action<ListItem> onSelected)
	{
		if (onSelected == null)
		{
			throw new ArgumentNullException("onSelected");
		}
		return new WidgetSelectedTrigger((Widget w) => ((ListItem)w).SelectionController, (Widget w) =>
		{
			onSelected((ListItem)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetSelectedTrigger(_getSelectionStateProvider, _onSelected);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_selectionStateProvider = _getSelectionStateProvider(widget);
		_selectionStateProvider.Selected += OnWidgetSelected;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_selectionStateProvider.Selected -= OnWidgetSelected;
		_selectionStateProvider = null;
	}

	/// <summary>
	/// Called when the widget is selected.
	/// </summary>
	private void OnWidgetSelected(object? sender, EventArgs e)
	{
		_onSelected(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
