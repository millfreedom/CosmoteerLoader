using System.Collections.Generic;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// Stores a ruleset for a game mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class Ruleset
{
	[Serialize(ReadContentOnly = true)]
	public readonly Dictionary<string, int> Options = new Dictionary<string, int>();
}
