using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal interface IBlueprintOverlaySettingsProvider
{
	/// <summary>
	/// Whether the caller considers the current operation to be valid.
	/// </summary>
	bool IsValid { get; }

	bool ShowBuffs { get; }

	int GetToggleMode(Ship ship, PartInfo part, ID<PartToggleGuiRules> id);
}
