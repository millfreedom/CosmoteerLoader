using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes an integer property indicating a mode that can change.
/// </summary>
internal interface IPartComponentMode
{
	/// <summary>
	/// Gets the current mode of this component.
	/// </summary>
	int Mode { get; }

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	event EventHandler<EventArgs> ModeChanged;
}
