using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game.Gui;

[ReflectiveSerialization(Explicit = true)]
internal class PartNetworkGuiRules
{
	/// <summary>
	/// The line rendered to visualise Part Network routes.
	/// </summary>
	[Serialize]
	public BasePartNetworkRouteLine DefaultRouteLine;

	/// <summary>
	/// The sprite rendered at the central joint between multiple route lines.
	/// </summary>
	[Serialize]
	public PartNetworkOverlayIcon DefaultRouteHubSprite;

	[Serialize]
	public PartNetworkOverlayIcon DefaultPortSprite;

	[Serialize]
	public Dictionary<ID<PartNetworkOverlayIcon>, PartNetworkOverlayIcon> OverlayIcons;

	[Serialize]
	public Material OverlayIconMaterial;

	[Serialize]
	public AtlasTextureParams OverlayIconsAtlasParams;

	[Serialize]
	public Dictionary<ID<BasePartNetworkRouteLine>, BasePartNetworkRouteLine> RouteLines;

	public Texture? OverlayIconAtlas;

	[GenericConstructor]
	private PartNetworkGuiRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		List<AtlasSprite> list = new List<AtlasSprite>();
		list.Add(DefaultRouteHubSprite.Sprite);
		list.Add(DefaultPortSprite.Sprite);
		list.AddRange(OverlayIcons.Values.Select((PartNetworkOverlayIcon i) => i.Sprite));
		IEnumerable<AtlasSprite> icons = new _003C_003Ez__ReadOnlyList<AtlasSprite>(list);
		AtlasTools.BuildAtlas(icons, OverlayIconsAtlasParams, loadNormals: false, out OverlayIconAtlas, out Texture _, out Texture _);
	}
}
