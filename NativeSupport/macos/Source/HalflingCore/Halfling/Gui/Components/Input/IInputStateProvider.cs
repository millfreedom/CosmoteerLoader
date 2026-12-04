using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Provides an InputState and an event that is invoked when the value changes.
/// </summary>
public interface IInputStateProvider
{
	/// <summary>
	/// Gets the current InputState.
	/// </summary>
	InputState InputState { get; }

	/// <summary>
	/// Invoked when the InputState has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<InputState>> InputStateChanged;
}
