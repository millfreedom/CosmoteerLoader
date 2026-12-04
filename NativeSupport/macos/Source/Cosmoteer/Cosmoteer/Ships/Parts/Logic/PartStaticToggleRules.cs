using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a static toggle part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "StaticToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartStaticToggleRules : PartComponentRules, IBlueprintComponentToggle
{
	[Serialize]
	public bool ToggleOn;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartStaticToggle(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartStaticToggle(this);
	}

	/// <summary>
	/// Returns whether this toggle is currently on.
	/// </summary>
	bool IBlueprintComponentToggle.IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return ToggleOn;
	}
}
