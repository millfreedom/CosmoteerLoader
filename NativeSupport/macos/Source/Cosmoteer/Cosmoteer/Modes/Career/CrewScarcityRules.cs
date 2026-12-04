using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for a particular crew scarcity level.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewScarcityRules
{
	[Serialize]
	[PortableHash]
	public ID<CrewScarcityRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString TipKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDefault;

	[Serialize]
	public Range<int> CrewFamePrereqFameRange;

	[Serialize]
	public int CrewFamePrereqFameRoundToMultiple;

	[Serialize]
	public Range<int> CrewFamePrereqCountRange;
}
