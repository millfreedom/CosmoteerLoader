using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// An option that the host can choose that determines how a game is won.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal struct VictoryCondition
{
	[Serialize]
	[PortableHash]
	public float DestructionGoal;

	[Serialize]
	public string NameFmtKey;

	[Serialize(Optional = true)]
	public bool IsDefault;
}
