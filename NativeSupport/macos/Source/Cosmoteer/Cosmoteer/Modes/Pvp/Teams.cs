using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// An option that the host can choose to select the number of teams.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct Teams
{
	[Serialize]
	[PortableHash]
	public int TeamCount;

	[Serialize]
	public string NameFmtKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
