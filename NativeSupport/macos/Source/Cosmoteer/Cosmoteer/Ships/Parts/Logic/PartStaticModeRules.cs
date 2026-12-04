using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a static mode part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "StaticMode")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartStaticModeRules : PartComponentRules, IBlueprintComponentMode
{
	[Serialize]
	public int Mode;

	/// <summary>
	/// Returns the current mode of this component.
	/// </summary>
	int IBlueprintComponentMode.GetBlueprintMode(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return Mode;
	}
}
