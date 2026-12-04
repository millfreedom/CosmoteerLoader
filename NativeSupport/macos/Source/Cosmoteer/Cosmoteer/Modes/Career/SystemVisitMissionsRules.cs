using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for system visitation missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SystemVisitMissionsRules
{
	[Serialize]
	public ID<MissionMetatype> Metatype;

	[Serialize]
	[PortableHash]
	[KeyValuePairNames(Key = "Tier", Value = "Fame")]
	public Dictionary<int, int> FamePrereqPerLowTier;

	[Serialize]
	[PortableHash]
	public List<RewardSpawner> Rewards;
}
