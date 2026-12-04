using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Base rules for part components that act as "lightning rods" for ExplosiveResourceDrain effects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ExplosiveResourceDrainSink")]
[ReflectivePortableHashing(Explicit = true)]
internal class ExplosiveResourceDrainSinkRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableInt AbsorbsResourceDrain;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat RecoveryRate = float.PositiveInfinity;

	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ExplosiveResourceDrainSink(this);
	}
}
