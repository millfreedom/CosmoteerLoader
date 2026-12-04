using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a range toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DistanceThreshold")]
[ReflectivePortableHashing(Explicit = true)]
internal class DistanceThresholdRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableFloat ThresholdDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseCommandDistance;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> GetDistanceFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ValueFalloffFromThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ValueFalloffFromThresholdExponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertValue;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new DistanceThreshold(this);
	}
}
