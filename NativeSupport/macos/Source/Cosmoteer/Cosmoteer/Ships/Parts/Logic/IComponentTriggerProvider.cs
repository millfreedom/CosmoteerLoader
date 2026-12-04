using System;

namespace Cosmoteer.Ships.Parts.Logic;

internal interface IComponentTriggerProvider
{
	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	event EventHandler<TriggerEventArgs> Triggered;
}
