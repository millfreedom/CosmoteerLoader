using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a boolean <see cref="P:Cosmoteer.Ships.Parts.Logic.IComponentToggleProvider.IsToggleOn" /> property and an event that is fired when the property changes.
/// </summary>
internal interface IComponentToggleProvider
{
	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	bool IsToggleOn { get; }

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IsToggleOnAnticipated { get; }

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	event EventHandler<EventArgs> ToggleChanged;
}
