using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// Stores rules for multiplayer elimination mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class EliminationModeRules : PvpModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	[PortableHash]
	public VictoryCondition[] VictoryConditions;

	[Serialize]
	public Color FullHealthColor;

	[Serialize]
	public Color ZeroHealthColor;
}
