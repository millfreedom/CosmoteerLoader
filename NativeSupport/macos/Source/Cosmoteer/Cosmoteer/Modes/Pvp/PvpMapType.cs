using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// An option that the host can choose that controls the density of asteroids.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct PvpMapType
{
	[Serialize]
	[PortableHash]
	public SimulationGenerator Generator;

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
