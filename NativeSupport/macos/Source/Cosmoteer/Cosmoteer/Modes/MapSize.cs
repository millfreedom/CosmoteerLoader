using Cosmoteer.Generators.Galaxies;
using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes;

/// <summary>
/// Stores information about a selectable map size.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class MapSize
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString TipKey;

	[Serialize]
	[PortableHash]
	public GalaxyGenerator MapGenerator;
}
