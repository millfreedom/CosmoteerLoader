using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui;

internal class PartNetworkOverlayIcon
{
	[Serialize]
	public AtlasSprite Sprite;

	/// <summary>
	/// The offset of the route line end position along the port's direction.
	/// </summary>
	[Serialize(Optional = true)]
	public float RouteLineOffset;

	/// <summary>
	/// The offset of the icon along the port's direction
	/// </summary>
	[Serialize(Optional = true)]
	public float EdgeOffset;

	/// <summary>
	/// Whether an additional line to the actual, un-offset edge should be drawn when the port is connected.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DrawLineToEdgeWhenConnected;

	[Serialize(Optional = true)]
	public Color? UnroutableColorFactor;
}
