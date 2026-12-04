using System;

namespace Halfling.Events;

/// <summary>
/// Provides a simple Triggered event that is invoked when an action occurs.
/// </summary>
public interface ITrigger
{
	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	event EventHandler<EventArgs> Triggered;
}
