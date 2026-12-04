using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores rules for the in-simulation gameplay GUI and overlays.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class SimGuiRules
{
	[Serialize]
	public Color ShipTextColorFactor;

	[Serialize]
	public ISprite SelectionOutlineSprite;

	[Serialize]
	public ISprite SelectionFillSprite;

	[Serialize]
	public ISprite FocusOutlineSprite;

	[Serialize]
	public ISprite FocusFillSprite;

	[Serialize]
	public CircleRenderer TentativeShipCircle;

	[Serialize]
	public CircleRenderer HiddenTentativeShipCircle;

	[Serialize]
	public CircleRenderer TentativeShipCrewCircle;

	[Serialize]
	public ISprite TentativeScheduledNuggetCollectSprite;

	[Serialize]
	public ISprite TentativeNuggetCollectSprite;

	[Serialize]
	public ISprite TentativeNuggetCantCollectSprite;

	[Serialize]
	public ISprite NuggetCancelCollectSprite;

	[Serialize]
	public CappedLine TentativeShipCrewLine;

	[Serialize]
	public CappedLine ShipVelocityLine;

	[Serialize]
	public float ShipVelocityLineScale;

	[Serialize]
	public CircleRenderer ShipAngularVelocityCircle;

	[Serialize]
	public ISprite ShipAngularVelocityArrow;

	[Serialize]
	public float ShipAngularVelocityScale;

	[Serialize]
	public CircleRenderer SelectedShipCircle;

	[Serialize]
	public CircleRenderer HiddenSelectedShipCircle;

	[Serialize]
	public Time SelectedShipCircleTweenTime;

	[Serialize]
	public Color SelectedShipCircleTweenFromColor;

	[Serialize]
	public CircleRenderer SelectedShipCrewCircle;

	[Serialize]
	public CappedLine SelectedShipCrewLine;

	[Serialize]
	public ISprite SelectedScheduledNuggetCollectSprite;

	[Serialize]
	public Time ScheduledNuggetCollectTweenDuration;

	[Serialize]
	public float ScheduledNuggetCollectTweenFromScale;

	[Serialize]
	public CircleRenderer ShipCrewWarningCircle;

	[Serialize]
	public CappedLine ShipCrewWarningLine;

	[Serialize]
	public CircleRenderer FocusShipCircle;

	[Serialize]
	public CappedLine DefaultWeaponCoverageLine;

	[Serialize]
	public CircleRenderer DefaultWeaponCoverageSectorArc;

	[Serialize]
	public CircleRenderer TentativeAttackCommandCircle;

	[Serialize]
	public CircleRenderer TentativeFollowCommandCircle;

	[Serialize]
	public CircleRenderer TentativeFtlCommandCircle;

	[Serialize]
	public CircleRenderer TentativeSalvageCommandCircle;

	[Serialize]
	public CircleRenderer CancelSalvageCommandCircle;

	[Serialize]
	public Cursor FocusModeCursor;

	[Serialize]
	public Cursor PartModeCursor;

	[Serialize]
	public Cursor NuggetCollectCursor;

	[Serialize]
	public Cursor NuggetCantCollectCursor;

	[Serialize]
	public Cursor CancelSalvageCollectCursor;

	[Serialize]
	public ISprite SalvageCollectionSelectionOutlineSprite;

	[Serialize]
	public ISprite SalvageCollectionSelectionFillSprite;

	[Serialize]
	public ISprite CancelSalvageCollectionSelectionOutlineSprite;

	[Serialize]
	public ISprite CancelSalvageCollectionSelectionFillSprite;

	[Serialize]
	public ISprite NuggetLocationOverlaySprite;

	[Serialize]
	public Time BlueprintTransitionDuration;

	[Serialize]
	public Time BackgroundTransitionDuration;

	[Serialize]
	public float BackgroundDimOpacity;

	[Serialize]
	public Time GridTransitionDuration;

	[Serialize]
	public Color ShipGridLiveModeColor;

	[Serialize]
	public Color ShipGridBlueprintModeColor;

	[Serialize]
	public Color ShipDarkenColor;

	[Serialize]
	public NineSlice SelectedPartNineSlice;

	[Serialize]
	public NineSlice TentativePartNineSlice;

	[Serialize]
	public NineSlice FocusPartNineSlice;

	[Serialize]
	public ISprite HealthBarBlockSprite;

	[Serialize]
	public float HealthBarHPPerBlock;

	[Serialize]
	public NineSlice ScheduledSalvageNineSlice;

	[Serialize]
	public NineSlice TentativeScheduledSalvageNineSlice;

	[Serialize]
	public NineSlice TentativeSalvageNineSlice;

	[Serialize]
	public NineSlice CancelSalvageNineSlice;

	[Serialize]
	public Time ScheduledSalvageNineSliceShrinkDuration;

	[Serialize]
	public float ScheduledSalvageNineSliceShrinkFromInflate;

	[Serialize]
	public ISprite ScheduledSalvageReticleSprite;

	[Serialize]
	public ISprite TentativeScheduledSalvageReticleSprite;

	[Serialize]
	public Range<float> ScheduledSalvageProgressFadeRange;

	[Serialize]
	public Cursor SalvageCursor;

	[Serialize]
	public ISoundEffect ShipSelectSound;

	[Serialize]
	public ISoundEffect ShipFocusSound;

	[Serialize]
	public ISoundEffect PartSelectSound;

	[Serialize]
	public ISoundEffect PartDeselectSound;

	[Serialize]
	public ISoundEffect FtlReadySound;

	[Serialize]
	public ISoundEffect NuggetCollectSound;

	[Serialize]
	public ISoundEffect NuggetCollectCancelSound;

	[Serialize]
	public ISoundEffect SalvageCancelSound;

	[Serialize]
	public ISoundEffect SalvageMineSound;

	[Serialize]
	public ISoundEffect GatherFloatingResourcesSound;
}
