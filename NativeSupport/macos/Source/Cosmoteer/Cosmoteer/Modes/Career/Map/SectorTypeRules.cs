using System.Collections.Generic;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Encounter;
using Cosmoteer.Modes.Career.TradeRoutes;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Map;

/// <summary>
/// Stores the rules for a particular type of MapNode sector.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SectorTypeRules
{
	[Serialize]
	[PortableHash]
	public ID<SectorTypeRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimSpawner.SpawnFlag>>? SpawnFlags;

	[Serialize]
	[PortableHash]
	public SimulationGenerator SystemGenerator;

	[Serialize]
	[PortableHash]
	public TradeRoutesRules TradeRoutes;

	[Serialize]
	[PortableHash]
	public ResourceDeliveryMissionRules ResourceDeliveryMissions;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BackgroundStyleRules>[]? BackgroundStyles;

	[Serialize]
	[PortableHash]
	public EncounterManagerRules EncounterRules;
}
