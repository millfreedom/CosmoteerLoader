using System;

namespace Halfling.Input;

/// <summary>
/// Exposes the state of a single boolean input button.
/// </summary>
public interface IInputButton
{
	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	bool IsDown { get; }

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	bool WasDown { get; }

	/// <summary>
	/// Gets whether this button was pressed between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	bool WasPressed { get; }

	/// <summary>
	/// Gets whether this button was released between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	bool WasReleased { get; }

	/// <summary>
	/// Invoked during InputManager.Poll() when IsDown switches from false to true.
	/// </summary>
	event EventHandler<EventArgs> Pressed;

	/// <summary>
	/// Invoked during InputManager.Poll() when IsDown switches from true to false.
	/// </summary>
	event EventHandler<EventArgs> Released;
}
