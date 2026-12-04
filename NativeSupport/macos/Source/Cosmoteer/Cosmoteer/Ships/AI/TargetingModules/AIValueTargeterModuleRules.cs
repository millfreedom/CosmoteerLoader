using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.TargetingModules;

/// <summary>
/// Stores rules for AI weapon targeting modules that target enemy parts based on their value.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueTargeter")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIValueTargeterModuleRules : AITargetingModuleRules
{
	[Serialize]
	[PortableHash]
	public int TargetChecksPerUpdate;

	[Serialize]
	[PortableHash]
	public float TargetSwitchThresholdFactor;

	[Serialize]
	[PortableHash]
	public float TargetValueFactorPerPenetrationDist;

	/// <summary>
	/// Returns a new AITargetingModule based on this rules object.
	/// </summary>
	public override AITargetingModule CreateModule(AIParameters? parameters)
	{
		return new AIValueTargeterModule(this);
	}
}
