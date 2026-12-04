using System;
using Halfling.Events;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget displays a tooltip.
/// </summary>
public class WidgetToolTipDisplayedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, WidgetToolTipDisplayController> _getToolTipDisplayController;

	private readonly Action<Widget> _onDisplayed;

	private WidgetToolTipDisplayController? _toolTipDisplayController;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetToolTipDisplayedTrigger that calls the specified delegate when the widget displays a tooltip.
	/// </summary>
	/// <param name="getToolTipDisplayController">A method that, given a Widget, returns the WidgetToolTipDisplayController component that this trigger should listen to.</param>
	public WidgetToolTipDisplayedTrigger(Func<Widget, WidgetToolTipDisplayController> getToolTipDisplayController, Action<Widget> onDisplayed)
	{
		if (getToolTipDisplayController == null)
		{
			throw new ArgumentNullException("getToolTipDisplayController");
		}
		if (onDisplayed == null)
		{
			throw new ArgumentNullException("onDisplayed");
		}
		_getToolTipDisplayController = getToolTipDisplayController;
		_onDisplayed = onDisplayed;
	}

	/// <summary>
	/// Creates a new WidgetToolTipDisplayedTrigger that calls the specified delegate when the widget displays a tooltip.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToolTipLabel.
	/// </summary>
	public static WidgetToolTipDisplayedTrigger ForToolTipLabel(Action<ToolTipLabel> onDisplayed)
	{
		if (onDisplayed == null)
		{
			throw new ArgumentNullException("onDisplayed");
		}
		return new WidgetToolTipDisplayedTrigger((Widget w) => ((ToolTipLabel)w).ToolTipDisplayController, (Widget w) =>
		{
			onDisplayed((ToolTipLabel)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetToolTipDisplayedTrigger that calls the specified delegate when the widget displays a tooltip.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToolTipBox.
	/// </summary>
	public static WidgetToolTipDisplayedTrigger ForToolTipBox(Action<ToolTipBox> onDisplayed)
	{
		return new WidgetToolTipDisplayedTrigger((Widget w) => ((ToolTipBox)w).TooltipLabel.ToolTipDisplayController, (Widget w) =>
		{
			onDisplayed((ToolTipBox)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetToolTipDisplayedTrigger(_getToolTipDisplayController, _onDisplayed);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_toolTipDisplayController = _getToolTipDisplayController(widget);
		_toolTipDisplayController.ToolTipDisplayed += OnWidgetToolTipDisplayed;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_toolTipDisplayController.ToolTipDisplayed -= OnWidgetToolTipDisplayed;
		_toolTipDisplayController = null;
	}

	/// <summary>
	/// Called when the widget displays a tool tip.
	/// </summary>
	private void OnWidgetToolTipDisplayed(object? sender, EventArgs e)
	{
		_onDisplayed(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
