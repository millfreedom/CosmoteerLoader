using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that stores a single unchanging toggle on/off value usable by other components.
/// </summary>
internal class PartStaticToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn { get; }

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentToggleProvider.ToggleChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new PartStaticToggle component.
	/// </summary>
	public PartStaticToggle(PartStaticToggleRules rules)
		: base(rules)
	{
		IsToggleOn = rules.ToggleOn;
	}
}
