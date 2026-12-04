using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

[ReflectiveSerialization(Explicit = true)]
internal struct PartNetworkPortOverlayOptions
{
	/// <summary>
	/// The ID of the custom overlay icon drawn to represent the port.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<PartNetworkOverlayIcon>? OverlayIcon = null;

	/// <summary>
	/// The ID of the additional icon to draw on the port's edge when connected, if any.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<PartNetworkOverlayIcon>? ConnectedEdgeIcon = null;

	/// <summary>
	/// The ID of the custom overlay route line drawn for the port's routes.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<BasePartNetworkRouteLine>? RouteLine = null;

	/// <summary>
	/// Whether this port wants its component to draw a 'route hub' sprite.
	/// A hub will be drawn if this is true for any connected ports.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DrawRouteHub = true;

	/// <summary>
	/// The mode determining when route lines should be drawn for the port.
	/// </summary>
	[Serialize(Optional = true)]
	public PartNetworkPortOverlayRouteDrawMode RouteDrawMode = PartNetworkPortOverlayRouteDrawMode.Always;

	/// <summary>
	/// The mode determining when the icon should be drawn for the port
	/// </summary>
	[Serialize(Optional = true)]
	public PartNetworkPortOverlayIconDrawMode IconDrawMode = PartNetworkPortOverlayIconDrawMode.Always;

	/// <summary>
	/// Whether the port's part will be highlighted when connected to a port on a part being placed.
	/// </summary>
	[Serialize(Optional = true)]
	public bool HighlightPartOnPrimaryConnection = false;

	/// <summary>
	/// The color of the highlight drawn when <see cref="F:Cosmoteer.Ships.Networks.PartNetworkPortOverlayOptions.HighlightPartOnPrimaryConnection" /> is true.
	/// </summary>
	[Serialize(Optional = true)]
	public Color PartHighlightColor = new Color(1f, 1f, 1f, 0.5f);

	/// <summary>
	/// The ID of a network node provider component that the highlight should spread from to all parts in its network, if any.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<PartComponentRules>? SpreadHighlightThroughNetwork = null;

	public PartNetworkPortOverlayOptions()
	{
	}
}
