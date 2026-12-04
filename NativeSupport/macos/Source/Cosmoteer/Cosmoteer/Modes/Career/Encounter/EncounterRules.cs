using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Generators.Simulation;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Encounter;

/// <summary>
/// Stores rules for an encounter that is spawned by a trigger
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[TrackMultipleReferences]
internal class EncounterRules
{
	[Serialize]
	[PortableHash]
	public ID<EncounterRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RandomWeight = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public SimSpawner.SpawnConditions? Conditions;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinOtherTriggersBeforeReTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RequiredReputation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<FactionRules>? RequiredReputationFaction;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> RandomSightRadiusRatio = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> RandomRadarRadiusRatio = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> RandomAddedDistanceFromPlayer = 0f;

	[Serialize]
	[PortableHash]
	[Editable]
	public SimulationGenerator EncounterGenerator;
}
