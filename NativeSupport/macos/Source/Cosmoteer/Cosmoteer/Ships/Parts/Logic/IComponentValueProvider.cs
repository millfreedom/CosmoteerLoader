using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a float <see cref="P:Cosmoteer.Ships.Parts.Logic.IComponentValueProvider.Value" /> property and an event that is fired when the property changes.
/// </summary>
internal interface IComponentValueProvider
{
	/// <summary>
	/// Gets the current value.
	/// </summary>
	float Value { get; }

	/// <summary>
	/// Invoked when the <see cref="P:Cosmoteer.Ships.Parts.Logic.IComponentValueProvider.Value" /> property changes.
	/// </summary>
	event EventHandler<EventArgs> ValueChanged;
}
