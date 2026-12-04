using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is clicked.
/// </summary>
public class WidgetClickedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, WidgetClickController> _getClickController;

	private readonly Action<Widget> _onClicked;

	private WidgetClickController? _clickController;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetClickedTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	/// <param name="getClickController">A method that, given a Widget, returns the WidgetClickController component that this trigger should listen to.</param>
	public WidgetClickedTrigger(Func<Widget, WidgetClickController> getClickController, Action<Widget> onClicked)
	{
		if (getClickController == null)
		{
			throw new ArgumentNullException("getClickController");
		}
		if (onClicked == null)
		{
			throw new ArgumentNullException("onClicked");
		}
		_getClickController = getClickController;
		_onClicked = onClicked;
	}

	/// <summary>
	/// Creates a new WidgetClickedTrigger that calls the specified delegate when the trigger is activated.
	/// The returned trigger is pre-configured to assume that the attached widget is a Button object or one of its subclasses.
	/// </summary>
	public static WidgetClickedTrigger ForButton(Action<Button> onClicked)
	{
		if (onClicked == null)
		{
			throw new ArgumentNullException("onClicked");
		}
		return new WidgetClickedTrigger((Widget w) => ((Button)w).ClickController, (Widget w) =>
		{
			onClicked((Button)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetClickedTrigger(_getClickController, _onClicked);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_clickController = _getClickController(widget);
		_clickController.Clicked += OnButtonClicked;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_clickController.Clicked -= OnButtonClicked;
		_clickController = null;
	}

	/// <summary>
	/// Called when the button is clicked.
	/// </summary>
	private void OnButtonClicked(object? sender, EventArgs e)
	{
		_onClicked(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
