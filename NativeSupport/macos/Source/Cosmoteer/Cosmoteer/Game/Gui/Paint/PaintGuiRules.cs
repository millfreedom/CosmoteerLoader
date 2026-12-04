using Cosmoteer.Ships;
using Cosmoteer.Simulation.Overlays;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// Stores rules related to the GUI for painting ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PaintGuiRules
{
	[Serialize]
	public ISprite PaintShipToolIcon;

	[Serialize]
	public ISprite LayerOnIcon;

	[Serialize]
	public ISprite LayerOffIcon;

	[Serialize]
	public CappedLine LayerDragLine;

	[Serialize]
	public MirrorLineRules MirrorLine;

	[Serialize]
	public ISprite RemoveDecalSprite;

	[Serialize]
	public ISprite GrabDecalSprite;

	[Serialize]
	public ISprite SelectDecalsSprite;

	[Serialize]
	public ISprite MirrorOffSprite;

	[Serialize]
	public ISprite MirrorOnSprite;

	[Serialize]
	public NineSlice RemoveDecalNineSlice;

	[Serialize]
	public CappedLine RemoveDecalXLine;

	[Serialize]
	public float RemoveDecalXLineRectDeflate;

	[Serialize]
	public NineSlice GrabDecalNineSlice;

	[Serialize]
	public Cursor GrabDecalCursor;

	[Serialize]
	public Cursor RemoveDecalCursor;

	[Serialize]
	public Cursor SelectDecalsCursor;

	[Serialize]
	public NineSlice SelectedDecalNineSlice;

	[Serialize]
	public NineSlice SelectedMirroredDecalNineSlice;

	[Serialize]
	public NineSlice TentativeSelectedDecalNineSlice;

	[Serialize]
	public NineSlice TentativeSelectedMirroredDecalNineSlice;

	[Serialize]
	public ISprite DecalSelectionOutlineSprite;

	[Serialize]
	public ISprite DecalSelectionFillSprite;

	[Serialize]
	public ISprite RotateLeftSprite;

	[Serialize]
	public ISprite RotateRightSprite;

	[Serialize]
	public ISprite FlipHorizontalSprite;

	[Serialize]
	public ISprite FlipVerticalSprite;

	[Serialize]
	public ISprite InvertSprite;

	[Serialize]
	public ISprite TrashcanSprite;

	[Serialize]
	public ISprite CopyDecalsSprite;

	[Serialize]
	public ISprite CutDecalsSprite;

	[Serialize]
	public ISprite PasteDecalsSprite;

	[Serialize]
	public ISprite DeleteDecalsSprite;

	[Serialize]
	public ISprite CancelPasteDecalsSprite;

	[Serialize]
	public ISprite PaintSchemeIcon;

	[Serialize]
	public DecalGroupRules[] FavoriteDecalsGroups;

	[Serialize]
	public ISprite FavoriteSprite;

	[Serialize]
	public ISoundEffect PaintSound;

	[Serialize]
	public ISoundEffect SetBasePaintSound;

	[Serialize]
	public ISoundEffect DeleteDecalSound;
}
