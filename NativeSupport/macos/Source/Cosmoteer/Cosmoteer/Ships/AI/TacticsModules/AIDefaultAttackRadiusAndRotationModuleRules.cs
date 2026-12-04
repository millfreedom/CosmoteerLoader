using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.TacticsModules;

/// <summary>
/// Stores rules for AI tactics modules that use the default ship attack radius and rotation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DefaultAttackRadiusAndRotation")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIDefaultAttackRadiusAndRotationModuleRules : AITacticsModuleRules
{
	[Serialize]
	[PortableHash]
	public float AttackRotationSwitchThresholdFactor;

	[Serialize]
	[PortableHash]
	public int AttackRotationsToCheck;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RotateOnly;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? UseSavedAboveHealth;

	/// <summary>
	/// Returns a new AITacticsModule based on this rules object.
	/// </summary>
	public override AITacticsModule CreateModule(AIParameters? parameters)
	{
		return new AIDefaultAttackRadiusAndRotationModule(this);
	}
}
