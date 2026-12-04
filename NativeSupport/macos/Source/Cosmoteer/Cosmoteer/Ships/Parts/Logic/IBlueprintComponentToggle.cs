using System;
using Cosmoteer.Data;
using Cosmoteer.Game;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a method that allows a component's toggle state to be determined using only the ship's blueprints and metadata.
/// </summary>
internal interface IBlueprintComponentToggle
{
	/// <summary>
	/// Returns whether this toggle is currently on.
	/// </summary>
	bool IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode);
}
