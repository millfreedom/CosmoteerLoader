using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that attack nearby enemies.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AggroEnemies")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIAggroEnemiesModuleRules : AIStrategyModuleRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float TargetSwitchThresholdFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float TargetDistanceFactorExponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AlreadyTargetedByAllyFactor = 1f;

	[Serialize]
	[PortableHash]
	public Time TargetFirepowerCacheTime;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AcquireAggroWithinRadar;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReleaseAggroWithinRadar;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RotateOnly;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool GotoLastKnownTargetLocation = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? AvoidableDoodadTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AvoidableDoodadBuffer;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIAggroEnemiesModule(this);
	}
}
