using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a PartBuffableValue component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BuffableValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartBuffableValueRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Value = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInBlueprints;

	public override bool HasBlueprintComponent => IncludeInBlueprints;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartBuffableValue(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartBuffableValue(this);
	}
}
