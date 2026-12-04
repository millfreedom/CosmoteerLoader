using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget enters a particular input state.
/// </summary>
public class WidgetInputStateTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, IInputStateProvider> _getInputStateProvider;

	private readonly Action<Widget, InputState> _onEnteredInputState;

	private readonly InputState _inputStateFlags;

	private readonly InputState _fromInputStateFlags;

	private IInputStateProvider? _inputStateProvider;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetInputStateTrigger that calls the specified delegate when the widget enters one of the specified input states.
	/// </summary>
	/// <param name="getInputStateProvider">A method that, given a Widget, returns the IInputStateProvider component that this trigger should listen to.</param>
	/// <param name="fromInputStateFlags">The previous input states from which this trigger can be invoked.</param>
	public WidgetInputStateTrigger(Func<Widget, IInputStateProvider> getInputStateProvider, InputState inputStateFlags, Action<Widget, InputState> onEnteredInputState, InputState fromInputStateFlags = InputState.All)
	{
		if (getInputStateProvider == null)
		{
			throw new ArgumentNullException("getInputStateProvider");
		}
		if (onEnteredInputState == null)
		{
			throw new ArgumentNullException("onEnteredInputState");
		}
		_getInputStateProvider = getInputStateProvider;
		_onEnteredInputState = onEnteredInputState;
		_inputStateFlags = inputStateFlags;
		_fromInputStateFlags = fromInputStateFlags;
	}

	/// <summary>
	/// Creates a new WidgetInputStateTrigger that calls the specified delegate when the widget enters one of the specified input states.
	/// The returned trigger is pre-configured to assume that the attached widget is a DynamicWidget or one of its subclasses.
	/// </summary>
	/// <param name="fromInputStateFlags">The previous input states from which this trigger can be invoked.</param>
	public static WidgetInputStateTrigger ForDynamicWidget(InputState inputStateFlags, Action<DynamicWidget, InputState> onEnteredInputState, InputState fromInputStateFlags = InputState.All)
	{
		if (onEnteredInputState == null)
		{
			throw new ArgumentNullException("onEnteredInputState");
		}
		return new WidgetInputStateTrigger((Widget w) => ((DynamicWidget)w).InputStateController, inputStateFlags, (Widget w, InputState i) =>
		{
			onEnteredInputState((DynamicWidget)w, i);
		}, fromInputStateFlags);
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetInputStateTrigger(_getInputStateProvider, _inputStateFlags, _onEnteredInputState, _fromInputStateFlags);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_inputStateProvider = _getInputStateProvider(widget);
		_inputStateProvider.InputStateChanged += OnWidgetInputStateChanged;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_inputStateProvider.InputStateChanged -= OnWidgetInputStateChanged;
		_inputStateProvider = null;
	}

	/// <summary>
	/// Called when the widget's input state has changed.
	/// </summary>
	private void OnWidgetInputStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		if ((e.NewValue & _inputStateFlags) != 0 && (e.OldValue & _inputStateFlags) == 0 && (e.OldValue & _fromInputStateFlags) != 0)
		{
			_onEnteredInputState(Widget, e.NewValue);
			Triggered?.Invoke(this, EventArgs.Empty);
		}
	}
}
