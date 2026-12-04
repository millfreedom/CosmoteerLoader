using Cosmoteer.Generators.Names;
using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Windows;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Stores rules for GUI elements specific to creative mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CreativeModeGuiRules
{
	[Serialize]
	public ISprite ShipLibraryIcon;

	[Serialize]
	public ISprite DoodadsIcon;

	[Serialize]
	public ISprite EditNodesIcon;

	[Serialize]
	public ISprite EditConnectionsIcon;

	[Serialize]
	public ISprite SelectObjectsIcon;

	[Serialize]
	public Cursor SelectObjectsCursor;

	[Serialize]
	public ISprite ObjectSelectionOutlineSprite;

	[Serialize]
	public ISprite ObjectSelectionFillSprite;

	[Serialize]
	public NineSlice SelectedObjectNineSlice;

	[Serialize]
	public NineSlice TentativeSelectedObjectNineSlice;

	[Serialize]
	public Color ObjectGhostColor;

	[Serialize]
	public ISprite ShipsPresentSprite;

	[Serialize]
	public Vector2 ShipsPresentSpriteOffset;

	[Serialize]
	public ISprite OtherPlayerCursorSprite;

	[Serialize]
	public Vector2 OtherPlayerCursorOffset;

	[Serialize]
	public NameGenerator DefaultNewNodeNameGenerator;

	[Serialize]
	public float DefaultNewNodeConnectionDistance;

	[Serialize]
	public Color DefaultNewNodeConnectionLineColor;

	[Serialize]
	public CappedLine DeleteConnectionLine;

	[Serialize]
	public SOSWidgetRules ObjectMoverWidget;

	[Serialize]
	public SOSWidgetRules ObjectRotatorWidget;

	[Serialize]
	public SOSWidgetRules ObjectScalerWidget;

	[Serialize]
	public SOSWidgetRules ObjectConfigWidget;
}
