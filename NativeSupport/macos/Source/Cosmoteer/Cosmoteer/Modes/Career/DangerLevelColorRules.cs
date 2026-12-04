using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for how a danger level's color should be determined.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DangerLevelColorRules
{
	[Serialize]
	public int Tier;

	[Serialize]
	public Color Color;
}
