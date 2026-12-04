using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// An option that the host can choose to give the game a time limit.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct TimeLimit
{
	[Serialize]
	[PortableHash]
	public float Seconds;

	[Serialize]
	public string NameFmtKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
