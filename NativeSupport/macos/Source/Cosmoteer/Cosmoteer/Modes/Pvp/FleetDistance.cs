using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// An option that the host can choose that controls the distance between each team's fleet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct FleetDistance
{
	[Serialize]
	[PortableHash]
	public float Distance;

	[Serialize]
	public string NameFmtKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
