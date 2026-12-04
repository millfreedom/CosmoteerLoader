using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartValueOperation" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartValueOperation" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueOperation")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueOperationRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ValueOperator Operator;

	[Serialize]
	[PortableHash]
	public ComponentValueReferenceRules ValueOne;

	[Serialize]
	[PortableHash]
	public ComponentValueReferenceRules ValueTwo;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinValue = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxValue = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float NaNFallbackValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public BlueprintInclusionMode IncludeInBlueprints;

	public override bool HasBlueprintComponent => IncludeInBlueprints != BlueprintInclusionMode.None;

	public override bool IncludeInLightweightBlueprintUpdates => IncludeInBlueprints == BlueprintInclusionMode.All;

	public override PartComponent CreateComponent()
	{
		return new PartValueOperation(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartValueOperation(this);
	}
}
