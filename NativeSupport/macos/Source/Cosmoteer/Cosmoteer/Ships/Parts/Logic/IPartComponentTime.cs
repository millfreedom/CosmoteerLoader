using System;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a Time property and an event that is fired when it changes.
/// </summary>
internal interface IPartComponentTime
{
	/// <summary>
	/// Gets the current time amount.
	/// </summary>
	Time Time { get; }

	/// <summary>
	/// Invoked when the Time property changes.
	/// </summary>
	event EventHandler<EventArgs> TimeChanged;
}
