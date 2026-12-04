using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.Domination;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct DoodadTypeCount
{
	[Serialize(AlternateAliases = new string[] { "0" })]
	[PortableHash]
	public ID<DoodadRules> DoodadID;

	[Serialize(AlternateAliases = new string[] { "1" })]
	[PortableHash]
	public int Count;

	[Serialize(Optional = true, AlternateAliases = new string[] { "2" })]
	[PortableHash]
	public SimSpawner.SpawnConditions? Conditions;
}
