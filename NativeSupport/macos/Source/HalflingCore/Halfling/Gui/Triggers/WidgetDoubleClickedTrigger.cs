using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is double-clicked.
/// </summary>
public class WidgetDoubleClickedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, WidgetClickController> _getClickController;

	private readonly Action<Widget> _onDoubleClicked;

	private WidgetClickController? _clickController;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetClickedTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	/// <param name="getClickController">A method that, given a Widget, returns the WidgetClickController component that this trigger should listen to.</param>
	public WidgetDoubleClickedTrigger(Func<Widget, WidgetClickController> getClickController, Action<Widget> onDoubleClicked)
	{
		if (getClickController == null)
		{
			throw new ArgumentNullException("getClickController");
		}
		if (onDoubleClicked == null)
		{
			throw new ArgumentNullException("onDoubleClicked");
		}
		_getClickController = getClickController;
		_onDoubleClicked = onDoubleClicked;
	}

	/// <summary>
	/// Creates a new WidgetDoubleClickedTrigger that calls the specified delegate when the trigger is activated.
	/// The returned trigger is pre-configured to assume that the attached widget is a Button object or one of its subclasses.
	/// </summary>
	public static WidgetDoubleClickedTrigger ForButton(Action<Button> onDoubleClicked)
	{
		if (onDoubleClicked == null)
		{
			throw new ArgumentNullException("onDoubleClicked");
		}
		return new WidgetDoubleClickedTrigger((Widget w) => ((Button)w).ClickController, (Widget w) =>
		{
			onDoubleClicked((Button)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetDoubleClickedTrigger(_getClickController, _onDoubleClicked);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_clickController = _getClickController(widget);
		_clickController.DoubleClicked += OnButtonDoubleClicked;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_clickController.DoubleClicked -= OnButtonDoubleClicked;
		_clickController = null;
	}

	/// <summary>
	/// Called when the button is double-clicked.
	/// </summary>
	private void OnButtonDoubleClicked(object? sender, EventArgs e)
	{
		_onDoubleClicked(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
