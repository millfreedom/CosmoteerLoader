using Cosmoteer.Modes.Pvp;
using Halfling.Serialization;

namespace Cosmoteer;

/// <summary>
/// A custom ruleset saved by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CustomRuleset : Ruleset
{
	[Serialize]
	public string Name;

	public CustomRuleset(string name)
	{
		Name = name;
	}

	private CustomRuleset()
	{
	}
}
