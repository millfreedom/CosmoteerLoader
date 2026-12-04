using System;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic;

internal class BlueprintPartStaticToggle : BlueprintPartComponent, IPartComponentToggle, IComponentToggleProvider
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
	public BlueprintPartStaticToggle(PartStaticToggleRules rules)
		: base(rules)
	{
		IsToggleOn = rules.ToggleOn;
	}
}
