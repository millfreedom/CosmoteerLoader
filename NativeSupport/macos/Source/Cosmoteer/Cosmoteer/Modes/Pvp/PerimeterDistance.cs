using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// An option that the host can choose to adjust the "perimeter of death".
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct PerimeterDistance
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	public string NameFmtKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
