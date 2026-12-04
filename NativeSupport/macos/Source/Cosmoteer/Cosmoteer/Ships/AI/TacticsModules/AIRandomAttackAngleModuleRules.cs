using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.TacticsModules;

/// <summary>
/// Stores rules for AI tactics modules that randomize the ship's attack angle.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RandomAttackAngle")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIRandomAttackAngleModuleRules : AITacticsModuleRules
{
	[Serialize]
	[PortableHash]
	public Range<Time> AttackAngleChangeInterval;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<Angle> AttackAngleChangeDelta = new Range<Angle>(0f - (float)Angle.OneEighty, Angle.OneEighty);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CoordinateFlanking;

	/// <summary>
	/// Returns a new AITacticsModule based on this rules object.
	/// </summary>
	public override AITacticsModule CreateModule(AIParameters? parameters)
	{
		return new AIRandomAttackAngleModule(this);
	}
}
