using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that cause the ship to repair itself when damaged.
/// The ship will hold position while repairing.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SelfRepair")]
[ReflectivePortableHashing(Explicit = true)]
internal class AISelfRepairModuleRules : AIStrategyModuleRules
{
	[Serialize]
	public int RepairChecksPerTick;

	[Serialize(Optional = true)]
	public bool RepairDamaged = true;

	[Serialize(Optional = true)]
	public bool RebuildDestroyed = true;

	[Serialize(Optional = true)]
	public bool AllowPartialRepair;

	[Serialize(Optional = true)]
	public bool AllowPartialRebuild;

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
		return new AISelfRepairModule(this);
	}
}
