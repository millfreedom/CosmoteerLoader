using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for map elements specific to career mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CareerModeMapRules
{
	[Serialize]
	public ISprite FriendliesPresentSprite;

	[Serialize]
	public Vector2 FriendliesPresentSpriteOffset;
}
