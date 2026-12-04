using System;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// Exposes a boolean on/off property and an event that is fired when the property changes.
/// </summary>
public interface IToggle
{
	/// <summary>
	/// Gets whether this toggle is currently in the 'on' state.
	/// </summary>
	bool IsOn { get; }

	/// <summary>
	/// Invoked when the IsOn property has changed.
	/// </summary>
	event EventHandler<EventArgs> IsOnChanged;
}
