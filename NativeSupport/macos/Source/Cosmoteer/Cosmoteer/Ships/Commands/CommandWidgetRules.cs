using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores the base rules for adjustable widgets attached to commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CommandWidgetRules
{
	[Serialize]
	public ISprite StateNoneSprite;

	[Serialize]
	public ISprite StateOverSprite;

	[Serialize]
	public ISprite StateDownSprite;

	[Serialize(Optional = true)]
	public Vector2 PixelOffset;

	[Serialize(Optional = true)]
	public Vector2 MaxWorldSize;

	[Serialize(Optional = true)]
	public Vector2 MaxShipRelativeSize;
}
