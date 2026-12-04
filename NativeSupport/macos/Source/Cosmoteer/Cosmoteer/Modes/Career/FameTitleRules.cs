using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for the fame required to earn a specific title.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class FameTitleRules
{
	[Serialize]
	[PortableHash]
	public int Fame;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	[PortableHash]
	public int WantedPoliceTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsVictory;

	[Serialize]
	[PortableHash]
	public float FameLevelMultiplier;
}
