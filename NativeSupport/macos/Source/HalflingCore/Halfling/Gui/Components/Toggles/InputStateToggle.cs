using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the input state of an IInputStateProvider.
/// </summary>
public class InputStateToggle : BaseToggle
{
	private readonly IInputStateProvider _isp;

	private readonly InputState _onWhenInStates;

	/// <summary>
	/// Creates a new InputStateToggle that is on according to the input state of the specified IInputStateProvider.
	/// </summary>
	/// <param name="onWhenInStates">This toggle will be on when the input state of the widget is in one of these input states.</param>
	public InputStateToggle(IInputStateProvider inputStateProvider, InputState onWhenInStates)
	{
		if (inputStateProvider == null)
		{
			throw new ArgumentNullException("inputStateProvider");
		}
		_isp = inputStateProvider;
		_onWhenInStates = onWhenInStates;
		WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(_isp, "InputStateChanged", OnInputStateChanged);
		OnInputStateChanged(null, null);
	}

	/// <summary>
	/// Called when the input state of the widget has changed.
	/// </summary>
	private void OnInputStateChanged(object? sender, ValueChangedEventArgs<InputState>? e)
	{
		IsOn = (_isp.InputState & _onWhenInStates) != 0;
	}
}
