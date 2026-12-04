using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// Stores an official ruleset for a game mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class OfficialRuleset : Ruleset
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString ShortNameKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
