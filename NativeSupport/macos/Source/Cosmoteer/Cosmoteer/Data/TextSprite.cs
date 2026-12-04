using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Data;

/// <summary>
/// Stores information about a single text sprite.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class TextSprite
{
	[Serialize(Alias = "")]
	public ISprite Sprite;

	[Serialize(Optional = true)]
	public bool ProportionalSize;
}
