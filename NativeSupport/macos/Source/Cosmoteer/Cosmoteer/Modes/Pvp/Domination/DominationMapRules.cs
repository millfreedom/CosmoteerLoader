using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Stores the rules for generation a domination mode map.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class DominationMapRules
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString DescriptionKey;

	[Serialize]
	[PortableHash]
	public int Teams;

	[Serialize]
	[PortableHash]
	public int[] CapturePointTypeCounts;

	[Serialize]
	[PortableHash]
	public int[] StartingCapturePointTypeCountsPerTeam;

	[Serialize(Optional = true)]
	[PortableHash]
	public DoodadTypeCount[]? DoodadTypeCounts;
}
