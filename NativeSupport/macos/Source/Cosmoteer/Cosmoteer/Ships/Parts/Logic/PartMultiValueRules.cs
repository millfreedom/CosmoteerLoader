using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part multi value component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MultiValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartMultiValueRules : BasePartMultiValueRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public BlueprintInclusionMode IncludeInBlueprints;

	public override bool HasBlueprintComponent => IncludeInBlueprints != BlueprintInclusionMode.None;

	public override bool IncludeInLightweightBlueprintUpdates => IncludeInBlueprints == BlueprintInclusionMode.All;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartMultiValue(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartMultiValue(this);
	}
}
