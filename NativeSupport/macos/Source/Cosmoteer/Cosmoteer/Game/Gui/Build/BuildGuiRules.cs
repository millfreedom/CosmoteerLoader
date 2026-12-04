using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Build.Stats;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Stores rules related to the GUI for modifying blueprints.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class BuildGuiRules
{
	[Serialize]
	public ISprite EditShipToolIcon;

	[Serialize]
	public Dictionary<ID<EditorGroupRules>, EditorGroupRules> EditorGroups;

	[Serialize]
	public Shader ColorReplaceShader;

	[Serialize]
	public Shader StackedPartGroupGlowShader;

	[Serialize]
	public Color StackedPartGroupGlowColor;

	[Serialize]
	public float StackedPartGroupGlowIterations;

	[Serialize]
	public float StackedPartGroupGlowDisplacement;

	[Serialize]
	public float StackedPartGroupIconScale;

	[Serialize]
	public BuildToolboxStatsGuiRules StatsGui;

	[Serialize]
	public MirrorLineRules MirrorLine;

	[Serialize]
	public int ErrorFlashCount;

	[Serialize]
	public Time ErrorFlashInterval;

	[Serialize]
	public Color BlueprintUnderlayColor;

	[Serialize]
	public Color AutoDoorValidColor;

	[Serialize]
	public Color AutoDoorInvalidColor;

	[Serialize]
	public Color AutoDoorInvalidCursorColor;

	[Serialize]
	public Color LegalDoorLocationColor1;

	[Serialize]
	public Color LegalDoorLocationColor2;

	[Serialize]
	public Time LegalDoorLocationInterval;

	[Serialize]
	public ISprite BlueprintsOffSprite;

	[Serialize]
	public ISprite BlueprintsOnSprite;

	[Serialize]
	public ISprite RemovePartSprite;

	[Serialize]
	public ISprite GrabPartSprite;

	[Serialize]
	public ISprite SelectPartsSprite;

	[Serialize]
	public ISprite RepairToolSprite;

	[Serialize]
	public ISprite ConstructionInProgressSprite;

	[Serialize]
	public ISprite MirrorOffSprite;

	[Serialize]
	public ISprite MirrorOnSprite;

	[Serialize]
	public NineSlice RemovePartNineSlice;

	[Serialize]
	public CappedLine RemovePartXLine;

	[Serialize]
	public float RemovePartXLineRectDeflate;

	[Serialize]
	public NineSlice UnRemovePartNineSlice;

	[Serialize]
	public NineSlice GrabPartNineSlice;

	[Serialize]
	public Cursor GrabPartCursor;

	[Serialize]
	public Cursor RemovePartCursor;

	[Serialize]
	public Cursor SelectPartsCursor;

	[Serialize]
	public Cursor RepairCursor;

	[Serialize]
	public NineSlice SelectedPartNineSlice;

	[Serialize]
	public NineSlice SelectedMirroredPartNineSlice;

	[Serialize]
	public NineSlice TentativeSelectedPartNineSlice;

	[Serialize]
	public NineSlice TentativeSelectedMirroredPartNineSlice;

	[Serialize]
	public NineSlice RepairPartNineSlice;

	[Serialize]
	public ISprite PartSelectionOutlineSprite;

	[Serialize]
	public ISprite PartSelectionFillSprite;

	[Serialize]
	public ISprite ProhibitedZoneSprite;

	[Serialize]
	public ISprite DeletedTileSprite;

	[Serialize]
	public Vector2 DeletedHorizontalDoorSpriteSize;

	[Serialize]
	public Vector2 DeletedVerticalDoorSpriteSize;

	[Serialize]
	public ISprite ConstructionBlockedSprite;

	[Serialize]
	public ISprite RotateLeftSprite;

	[Serialize]
	public ISprite RotateRightSprite;

	[Serialize]
	public ISprite FlipHorizontalSprite;

	[Serialize]
	public ISprite FlipVerticalSprite;

	[Serialize]
	public ISprite TrashcanSprite;

	[Serialize]
	public ISprite CopyPartsSprite;

	[Serialize]
	public ISprite CutPartsSprite;

	[Serialize]
	public ISprite PastePartsSprite;

	[Serialize]
	public ISprite DeletePartsSprite;

	[Serialize]
	public ISprite CancelPastePartsSprite;

	[Serialize]
	public ISoundEffect BuildSound;

	[Serialize]
	public ISoundEffect BlueprintModeOnSound;

	[Serialize]
	public ISoundEffect MakeItSoSound;

	[Serialize]
	public ISoundEffect BlueprintAddSound;

	[Serialize]
	public ISoundEffect BlueprintDeleteSound;

	[Serialize]
	public ISoundEffect BlueprintMakeItSoSound;

	[Serialize]
	public ISoundEffect BlueprintDiscedModificationsPopupSound;

	[Serialize]
	public ISoundEffect BlueprintDiscedModificationsConfirmedSound;

	[Serialize]
	public ISoundEffect RepairSound;

	[Serialize]
	public ISoundEffect RepairAllSound;

	[Serialize]
	public ISoundEffect CancelConstructionSound;

	[Serialize]
	public ISoundEffect CancelAllSound;

	[Serialize]
	public ISoundEffect ItemFlipFirstSound;

	[Serialize]
	public ISoundEffect ItemFlipSecondSound;

	[Serialize]
	public ISoundEffect RotateLeftSound;

	[Serialize]
	public ISoundEffect RotateRightSound;

	[Serialize]
	public int MediumModuleMaxArea;

	[Serialize]
	public int SmallModuleMaxArea;

	[Serialize]
	public ISoundEffect SmallModulePutdownSound;

	[Serialize]
	public ISoundEffect MediumModulePutdownSound;

	[Serialize]
	public ISoundEffect LargeModulePutdownSound;

	[Serialize]
	public ISoundEffect StructurePutdownSound;

	[Serialize]
	public ISoundEffect FloorModulePutdownSound;

	[Serialize]
	public ISoundEffect DoorModulePutdownSound;

	[Serialize]
	public ISoundEffect SmallModuleBlueprintPutdownSound;

	[Serialize]
	public ISoundEffect MediumModuleBlueprintPutdownSound;

	[Serialize]
	public ISoundEffect LargeModuleBlueprintPutdownSound;

	[Serialize]
	public ISoundEffect StructureBlueprintPutdownSound;

	[Serialize]
	public ISoundEffect FloorModuleBlueprintPutdownSound;

	[Serialize]
	public ISoundEffect DoorModuleBlueprintPutdownSound;

	[Serialize]
	public float FtlOverlayAlpha;

	[Serialize]
	public Range<float> FtlOverlayHueRange;

	[Serialize]
	public CappedLine CrewPathLine;

	[Serialize]
	public CappedLine CrewPathWarningLine;

	[Serialize]
	public CappedLine CrewPathStrongWarningLine;

	[Serialize]
	public int CrewPathLineWarningDist;

	[Serialize]
	public int CrewPathLineStrongWarningDist;

	[Serialize]
	public float CrewPathLineUSpeed;

	[Serialize]
	public Vector2 CrewPathOverlapSeparation;

	[Serialize]
	public int FavoriteGroups;

	[Serialize]
	public ISprite FavoriteSprite;

	[Serialize]
	public ISprite CenterOfMassSprite;
}
