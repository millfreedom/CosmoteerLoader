using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Encounter;

/// <summary>
/// Stores rules for the spawning of encounter triggers and the handling of encounters
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class EncounterManagerRules
{
	[Serialize]
	[PortableHash]
	public float MinTimeBetweenEncounters;

	[Serialize]
	[PortableHash]
	public float TimeBeforeForcedRegenerate;

	[Serialize]
	[PortableHash]
	public float TriggerRadius;

	[Serialize]
	[PortableHash]
	public SimulationGenerator EncounterTriggersGenerator;

	[Serialize]
	[PortableHash]
	public EncounterRules[] PossibleEncounters;
}
