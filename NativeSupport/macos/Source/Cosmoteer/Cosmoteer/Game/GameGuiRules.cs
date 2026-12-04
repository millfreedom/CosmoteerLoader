using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Gui.Developer;
using Cosmoteer.Game.Gui.Paint;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Windows;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for the in-game gameplay GUI.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class GameGuiRules
{
	[Serialize]
	public ISoundEffect MoneyTickUpSound;

	[Serialize]
	public ISoundEffect MoneyTickDownSound;

	[Serialize]
	public ISoundEffect FameTickUpSound;

	[Serialize]
	public ISoundEffect FameTickDownSound;

	[Serialize]
	public UIColorRules Colors;

	[Serialize]
	public ObjectIndicatorRules ObjectIndicators;

	[Serialize]
	public BuildGuiRules Build;

	[Serialize]
	public PaintGuiRules Paint;

	[Serialize]
	public BrushRules[][] Brushes;

	[Serialize]
	public CrewGuiRules Crew;

	[Serialize]
	public ResourceGuiRules Resources;

	[Serialize]
	[PortableHash]
	public MinimapRules Minimap;

	[Serialize]
	public PartNetworkGuiRules PartNetworks;

	[Serialize]
	public PartStatRules[] PartStats;

	[Serialize]
	public Dictionary<ID<PartFeature>, string> PartFeatures;

	[Serialize]
	public DeveloperToolbarRules DeveloperToolbar;

	[Serialize]
	public ISprite CloseHudButtonIcon;

	[Serialize]
	public ISprite RoofToggleOnIcon;

	[Serialize]
	public ISprite RoofToggleOffIcon;

	[Serialize]
	public ISprite FormationIcon;

	[Serialize]
	public ISprite CancelFormationIcon;

	[Serialize]
	public ISprite DirectControlOnIcon;

	[Serialize]
	public ISprite DirectControlOffIcon;

	[Serialize]
	public ISprite MoveIcon;

	[Serialize]
	public ISprite RotateIcon;

	[Serialize]
	public ISprite StrafeIcon;

	[Serialize]
	public ISprite AttackIcon;

	[Serialize]
	public ISprite SalvageIcon;

	[Serialize]
	public ISprite FtlJumpIcon;

	[Serialize]
	public ISprite HaltIcon;

	[Serialize]
	public ISprite SummonCrewIcon;

	[Serialize]
	public ISprite SpeedometerBacking;

	[Serialize]
	public ISprite SpeedometerNeedle;

	[Serialize]
	public Range<float> SpeedometerNeedleSpeedRange;

	[Serialize]
	public Range<Angle> SpeedometerNeedleAngleRange;

	[Serialize]
	public ISprite CrewEvaIcon;

	[Serialize]
	public ISprite UnderConstructionIcon;

	[Serialize]
	public ISprite ConstructionBlockedIcon;

	[Serialize]
	public ISprite NoControlIcon;

	[Serialize]
	public ISprite NewShipIcon;

	[Serialize]
	public Cursor MoveCursor;

	[Serialize]
	public Cursor StrafeCursor;

	[Serialize]
	public Cursor RotateCursor;

	[Serialize]
	public Cursor AttackCursor;

	[Serialize]
	public Cursor TargetCursor;

	[Serialize]
	public Cursor DirectControlAimCursor;

	[Serialize]
	public Cursor DirectControlAimDisabledCursor;

	[Serialize]
	public float DirectControlMaxTargetDistance;

	[Serialize]
	public CircleRenderer DirectControlSoftTargetCircle;

	[Serialize]
	public CircleRenderer DirectControlHardTargetCircle;

	[Serialize(Optional = true)]
	public ISoundEffect DirectControlHardTargetSound;

	[Serialize]
	public ISprite CancelPartSelectionIcon;

	[Serialize]
	public ISprite TargetIcon;

	[Serialize]
	public ISprite CancelTargetIcon;

	[Serialize]
	public AdjustWeaponCoverageGuiRules AdjustWeaponCoverage;

	[Serialize]
	public ISprite AutoThrustOffIcon;

	[Serialize]
	public ISprite AutoThrustOnIcon;

	[Serialize]
	public ISprite MenuIcon;

	[Serialize]
	public ISprite GalaxyMapIcon;

	[Serialize]
	public ISprite PauseSprite;

	[Serialize]
	public ISprite UnpauseSprite;

	[Serialize]
	public ISprite IncreaseSpeedSprite;

	[Serialize]
	public ISprite DecreaseSpeedSprite;

	[Serialize]
	public PartTriggerGuiRules[] PartTriggers;

	[Serialize]
	public PartTargeterGuiRules[] PartTargeters;

	[Serialize]
	public PartToggleGuiRules[] PartToggles;

	[Serialize]
	public PartColorGuiRules[] PartColors;

	[Serialize]
	public Dictionary<ID<PartHighlightGuiRules>, PartHighlightGuiRules> PartHighlights;

	[Serialize]
	public ISoundEffect ErrorSound;

	[Serialize]
	public int ErrorFlashCount;

	[Serialize]
	public float ErrorFlashInterval;

	[Serialize]
	public ISprite ErrorFlashSprite;

	[Serialize]
	public ISoundEffect PlotCourseLocalSound;

	[Serialize]
	public ISoundEffect PlotCourseGalaxySound;

	[Serialize]
	public ISoundEffect SummonCrewSound;

	[Serialize]
	public Color ShipLogoColorFactor;

	[Serialize]
	public Color ShipLogoRedprintsColor;

	[Serialize]
	public Color ShipLogoUnselectedColorFactor;

	[Serialize]
	public Color FtlPointColor;

	[Serialize]
	public Cursor FtlJumpCursor;

	[Serialize]
	public CappedLine FtlJumpLine;

	[Serialize]
	public float FtlJumpLinePulseSpeed;

	[Serialize]
	[PortableHash]
	public Color[] MPPlayerColors;

	[Serialize]
	public ISoundEffect ShipHiddenSound;

	[Serialize]
	public ISoundEffect ShipRevealedSound;

	[Serialize]
	public ISoundEffect LaunchGameSound;

	[Serialize]
	public ISoundEffect TimePauseSound;

	[Serialize]
	public ISoundEffect TimeContinueSound;

	[Serialize]
	public ISoundEffect OpenBuildRepairMenuSound;

	[Serialize]
	public ISoundEffect OpenPaintMenuSound;

	[Serialize]
	public ISoundEffect OpenCrewMenuSound;

	[Serialize]
	public ISoundEffect OpenResourcesMenuSound;

	[Serialize]
	public ISoundEffect OpenCommsMenuSound;

	[Serialize]
	public ISoundEffect CloseCommsMenuSound;

	[Serialize]
	public ISoundEffect CloseNonCommsMenuSound;

	[Serialize]
	public ISoundEffect CopySound;

	[Serialize]
	public ISoundEffect CutSound;

	[Serialize]
	public ISoundEffect PasteSound;

	[Serialize]
	public ISoundEffect StartSalvageSelectSound;

	[Serialize]
	public ISoundEffect StopSalvageSelectSound;

	[Serialize]
	public ISoundEffect DeletePartInBinSound;

	[Serialize]
	public ISoundEffect ShowShipInteriorSound;

	[Serialize]
	public ISoundEffect HideShipInteriorSound;

	[Serialize]
	public ISoundEffect StartTradeSound;

	[Serialize]
	public ISoundEffect ShowGalaxyMapSound;

	[Serialize]
	public ISoundEffect HideGalaxyMapSound;

	[Serialize]
	public ISoundEffect AllCrewInsideSound;

	[Serialize]
	public ISoundEffect FirstCrewLeftSound;

	[Serialize]
	public ISoundEffect CrewDistanceWarningSound;

	[Serialize]
	public ISoundEffect BlueprintUnlockedSound;

	[Serialize]
	public ISoundEffect GenericPutdownSound;

	[Serialize]
	public ISoundEffect AmbientTradeLoopSound;

	[Serialize]
	public float SeenShipPingDuration;

	public IReadOnlyDictionary<ID<PartTriggerGuiRules>, PartTriggerGuiRules> TriggerGuisByID { get; }

	public IReadOnlyDictionary<ID<PartTargeterGuiRules>, PartTargeterGuiRules> TargeterGuisByID { get; }

	public IReadOnlyDictionary<ID<PartToggleGuiRules>, PartToggleGuiRules> ToggleGuisByID { get; }

	public IReadOnlyDictionary<ID<PartColorGuiRules>, PartColorGuiRules> ColorGuisByID { get; }

	[GenericConstructor]
	public GameGuiRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		Dictionary<ID<PartTriggerGuiRules>, PartTriggerGuiRules> triggersByID = new Dictionary<ID<PartTriggerGuiRules>, PartTriggerGuiRules>();
		PartTriggerGuiRules[] partTriggers = PartTriggers;
		foreach (PartTriggerGuiRules trigger in partTriggers)
		{
			triggersByID.Add(trigger.TriggerID, trigger);
		}
		TriggerGuisByID = triggersByID;
		Dictionary<ID<PartTargeterGuiRules>, PartTargeterGuiRules> targetersByID = new Dictionary<ID<PartTargeterGuiRules>, PartTargeterGuiRules>();
		PartTargeterGuiRules[] partTargeters = PartTargeters;
		foreach (PartTargeterGuiRules targeter in partTargeters)
		{
			targetersByID.Add(targeter.TargeterID, targeter);
		}
		TargeterGuisByID = targetersByID;
		Dictionary<ID<PartToggleGuiRules>, PartToggleGuiRules> togglesByID = new Dictionary<ID<PartToggleGuiRules>, PartToggleGuiRules>();
		PartToggleGuiRules[] partToggles = PartToggles;
		foreach (PartToggleGuiRules toggle in partToggles)
		{
			togglesByID.Add(toggle.ToggleID, toggle);
		}
		ToggleGuisByID = togglesByID;
		Dictionary<ID<PartColorGuiRules>, PartColorGuiRules> colorsByID = new Dictionary<ID<PartColorGuiRules>, PartColorGuiRules>();
		PartColorGuiRules[] partColors = PartColors;
		foreach (PartColorGuiRules color in partColors)
		{
			colorsByID.Add(color.ColorID, color);
		}
		ColorGuisByID = colorsByID;
		foreach (BuffType buff in GameApp.Rules.Buffs.Values)
		{
			if (buff.RectFillColor != default(Color))
			{
				PartHighlights.Add(new ID<PartHighlightGuiRules>(buff.BuffID.ToString()), new PartHighlightGuiRules(buff.RectFillColor, buff.RectBorderColor));
			}
		}
	}
}
