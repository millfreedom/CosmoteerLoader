using System;
using Cosmoteer.Data;
using Cosmoteer.Game;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a method that allows a component's mode to be determined using only the ship's blueprints and metadata.
/// </summary>
internal interface IBlueprintComponentMode
{
	/// <summary>
	/// Returns the current mode of this component.
	/// </summary>
	int GetBlueprintMode(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode);
}
