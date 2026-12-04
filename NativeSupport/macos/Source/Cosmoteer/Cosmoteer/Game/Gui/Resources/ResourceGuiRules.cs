using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Stores rules related to the GUI for managing the ship's resources.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ResourceGuiRules
{
	[Serialize]
	public ISprite ToolIcon;

	[Serialize]
	public ISprite GrabToolIcon;

	[Serialize]
	public ISprite ClearToolIcon;

	[Serialize]
	public ISprite SupplyChainToolOffIcon;

	[Serialize]
	public ISprite SupplyChainToolOnIcon;

	[Serialize]
	public MirrorLineRules MirrorLine;

	[Serialize]
	public ISprite MirrorOffSprite;

	[Serialize]
	public ISprite MirrorOnSprite;

	[Serialize]
	public Color StorageHighlightDimColor;

	[Serialize]
	public NineSlice StorageHighlightNineSlice;

	[Serialize]
	public NineSlice StorageHighlightConsumptionOnNineSlice;

	[Serialize]
	public NineSlice StorageHighlightConsumptionOffNineSlice;

	[Serialize]
	public NineSlice StorageHighlightSupplyOnNineSlice;

	[Serialize]
	public NineSlice StorageHighlightSupplyOffNineSlice;

	[Serialize]
	public Range<Color> StorageHighlightColorLerpRange;

	[Serialize]
	public Time StorageHighlightColorLerpInterval;

	[Serialize]
	public float TypedStorageGridInset;

	[Serialize]
	public float FlexStorageGridInset;

	[Serialize]
	public CircleRenderer NuggetHighlightCircle;

	[Serialize]
	public Color TileCountTextColor;

	[Serialize]
	public int TileCountTextFontSize;

	[Serialize]
	public HAlignment TileCountTextHAlignment;

	[Serialize]
	public VAlignment TileCountTextVAlignment;

	[Serialize]
	public Vector2 TileCountTextOffset;

	[Serialize]
	public string TileCountIncreaseFmt;

	[Serialize]
	public string TileCountDecreaseFmt;

	[Serialize]
	public string TileCountZeroIncreaseFmt;

	[Serialize]
	public Color TileTypeOverlayUnselectedEmptyColor;

	[Serialize]
	public Color TileTypeOverlaySelectedPresentColor;

	[Serialize]
	public Color TileTypeOverlaySelectedEmptyColor;

	[Serialize]
	public Color TileTypeOverlayIncorrectColor;

	[Serialize]
	public Color TileTypeOverlayCursorColor;

	[Serialize]
	public CappedLine ResourceTransferLine;

	[Serialize]
	public Color ResourceTransferLineUnselectedSourceColor;

	[Serialize]
	public Color ResourceTransferLineSelectedSourceColor;

	[Serialize]
	public Color ResourceTransferLineUnselectedCrewColor;

	[Serialize]
	public Color ResourceTransferLineSelectedCrewColor;

	[Serialize]
	public Cursor SetResourceTypeCursor;

	[Serialize]
	public ISprite SetResourceTypeTileHoverSprite;

	[Serialize]
	public Cursor ClearResourceTypeCursor;

	[Serialize]
	public ISprite ClearResourceTypeTileHoverSprite;

	[Serialize]
	public ISoundEffect SetResourceTypeSound;

	[Serialize]
	public ISoundEffect ClearResourceTypeSound;

	[Serialize]
	public Cursor MoveResourcesPickUpCursor;

	[Serialize]
	public Cursor MoveResourcesPutDownCursor;

	[Serialize]
	public ISprite MoveResourcesTileHoverPickUpSprite;

	[Serialize]
	public ISprite MoveResourcesTileHoverPutDownSprite;

	[Serialize]
	public CappedLine MoveResourcesCursorLine;

	[Serialize]
	public float MoveResourcesCursorLineSpeed;

	[Serialize]
	public ISoundEffect PickUpResourcesSound;

	[Serialize]
	public ISoundEffect PutDownResourcesSound;

	[Serialize]
	public ISprite EjectResourcesSprite;

	[Serialize]
	public ToggledImageButton ConsumptionToggleButton;

	[Serialize]
	public ToggledImageButton SupplyToggleButton;

	[Serialize]
	public NineSlice PartHighlightNineSlice;

	[Serialize]
	public float PartHighlightTweenTime;

	[Serialize]
	public NineSlice SelectedPartNineSlice;

	[Serialize]
	public NineSlice SelectedMirroredPartNineSlice;

	[Serialize]
	public NineSlice TentativePartNineSlice;

	[Serialize]
	public NineSlice TentativeMirroredPartNineSlice;

	[Serialize]
	public NineSlice TentativeTargetNineSlice;

	[Serialize]
	public Color ProducerOverlayDimColor;

	[Serialize]
	public Range<Color> ProducerOverlayPulsingColorRange;

	[Serialize]
	public Time ProducerOverlayPulseInterval;

	[Serialize]
	public Color ProducerOverlaySelectedColor;

	[Serialize]
	public Color ConsumerOverlayDimColor;

	[Serialize]
	public Range<Color> ConsumerOverlayPulsingColorRange;

	[Serialize]
	public Time ConsumerOverlayPulseInterval;

	[Serialize]
	public Color ConsumerOverlaySelectedColor;

	[Serialize]
	public ISprite OverlayBackgroundSprite;

	[Serialize]
	public ISprite GenericTypeOverlay;

	[Serialize]
	public ISprite ClearSupplyTargetsIcon;

	[Serialize]
	public ISprite SupplierSelectionOutlineSprite;

	[Serialize]
	public ISprite SupplierSelectionFillSprite;

	[Serialize]
	public CappedLine SupplyLineDim;

	[Serialize]
	public CappedLine SupplyLineFull;

	[Serialize]
	public CappedLine SupplyLineSelected;

	[Serialize]
	public CappedLine TentativeSupplyLine;

	[Serialize]
	public float SupplyLineUSpeed;

	[Serialize]
	public Cursor SupplyChainToolCursor;

	[Serialize]
	public Cursor SupplyChainToolSelectionCursor;

	[Serialize]
	public ISoundEffect SupplierSelectSound;

	[Serialize]
	public ISoundEffect SupplierDeselectSound;

	[Serialize]
	public ISoundEffect AddSupplyTargetSound;

	[Serialize]
	public ISoundEffect RemoveSupplyTargetSound;

	[Serialize]
	public ISprite ResourceTransferProgressAnimationSprite;
}
