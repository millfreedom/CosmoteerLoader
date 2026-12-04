using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships.AI;
using Halfling;
using Halfling.Audio;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules related to the "wanted" system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class WantedRules
{
	[Serialize]
	[PortableHash]
	public float SearchRadius;

	[Serialize]
	[PortableHash]
	public float AggroRadius;

	[Serialize]
	[PortableHash]
	public Time SearchingExpireTime;

	[Serialize]
	[PortableHash]
	public ID<BuiltinShipTag>[] PoliceShipTags;

	[Serialize]
	[PortableHash]
	public Range<float> PoliceSpawnDistance;

	[Serialize]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? PoliceSpawnAvoidableDoodadTags;

	[Serialize]
	[PortableHash]
	public float PoliceSpawnAvoidableDoodadBuffer;

	[Serialize]
	[PortableHash]
	public ID<ShipAIRules> PoliceAIType;

	[Serialize]
	[PortableHash]
	public Time MultiThreadedPoliceSpawnDelay;

	[Serialize]
	public ISoundEffect WantedAlertSound;
}
