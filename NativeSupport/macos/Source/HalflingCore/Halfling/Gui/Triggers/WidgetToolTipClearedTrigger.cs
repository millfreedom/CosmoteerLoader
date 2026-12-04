using System;
using Halfling.Events;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget clears a tooltip.
/// </summary>
public class WidgetToolTipClearedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, WidgetToolTipDisplayController> _getToolTipDisplayController;

	private readonly Action<Widget> _onCleared;

	private WidgetToolTipDisplayController? _toolTipDisplayController;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetToolTipClearedTrigger that calls the specified delegate when the widget clears a tooltip.
	/// </summary>
	/// <param name="getToolTipDisplayController">A method that, given a Widget, returns the WidgetToolTipDisplayController component that this trigger should listen to.</param>
	public WidgetToolTipClearedTrigger(Func<Widget, WidgetToolTipDisplayController> getToolTipDisplayController, Action<Widget> onCleared)
	{
		if (getToolTipDisplayController == null)
		{
			throw new ArgumentNullException("getToolTipDisplayController");
		}
		if (onCleared == null)
		{
			throw new ArgumentNullException("onCleared");
		}
		_getToolTipDisplayController = getToolTipDisplayController;
		_onCleared = onCleared;
	}

	/// <summary>
	/// Creates a new WidgetToolTipClearedTrigger that calls the specified delegate when the widget clears a tooltip.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToolTipLabel.
	/// </summary>
	public static WidgetToolTipClearedTrigger ForToolTipLabel(Action<ToolTipLabel> onCleared)
	{
		if (onCleared == null)
		{
			throw new ArgumentNullException("onCleared");
		}
		return new WidgetToolTipClearedTrigger((Widget w) => ((ToolTipLabel)w).ToolTipDisplayController, (Widget w) =>
		{
			onCleared((ToolTipLabel)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetToolTipClearedTrigger that calls the specified delegate when the widget clears a tooltip.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToolTipBox.
	/// </summary>
	public static WidgetToolTipClearedTrigger ForToolTipBox(Action<ToolTipBox> onCleared)
	{
		return new WidgetToolTipClearedTrigger((Widget w) => ((ToolTipBox)w).TooltipLabel.ToolTipDisplayController, (Widget w) =>
		{
			onCleared((ToolTipBox)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetToolTipClearedTrigger(_getToolTipDisplayController, _onCleared);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_toolTipDisplayController = _getToolTipDisplayController(widget);
		_toolTipDisplayController.ToolTipCleared += OnWidgetToolTipCleared;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_toolTipDisplayController.ToolTipCleared -= OnWidgetToolTipCleared;
		_toolTipDisplayController = null;
	}

	/// <summary>
	/// Called when the widget clears a tool tip.
	/// </summary>
	private void OnWidgetToolTipCleared(object? sender, EventArgs e)
	{
		_onCleared(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
