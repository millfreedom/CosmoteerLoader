using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for the mirror line.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MirrorLineRules
{
	[Serialize]
	public Color MirrorLineColor;

	[Serialize]
	public ISprite HandleSprite;

	[Serialize]
	public Vector2 HandleSize;
}
