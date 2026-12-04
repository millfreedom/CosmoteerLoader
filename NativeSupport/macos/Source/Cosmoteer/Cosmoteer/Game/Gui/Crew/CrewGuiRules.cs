using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Stores rules related to the GUI for managing the ship's crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CrewGuiRules
{
	[Serialize]
	public Cursor SelectCrewCursor;

	[Serialize]
	public Cursor AssignToSquadCursor;

	[Serialize]
	public Cursor SetCrewRoleCursor;

	[Serialize]
	public Cursor TargetToolCursor;

	[Serialize]
	public Cursor TargetToolSelectionCursor;

	[Serialize]
	public ISprite ToolIcon;

	[Serialize]
	public ISprite RosterIcon;

	[Serialize]
	public ISprite SelectCrewIcon;

	[Serialize]
	public ISprite TargetToolOffIcon;

	[Serialize]
	public ISprite TargetToolOnIcon;

	[Serialize]
	public ISprite ClearSquadTargetsIcon;

	[Serialize]
	public ISprite TransferCrewIcon;

	[Serialize]
	public ISprite CrewSelectionOutlineSprite;

	[Serialize]
	public ISprite CrewSelectionFillSprite;

	[Serialize]
	public ISoundEffect CrewSelectSound;

	[Serialize]
	public ISoundEffect AssignToSquadSound;

	[Serialize]
	public ISoundEffect ChangeRoleColorSound;

	[Serialize]
	public ISoundEffect SetCrewRoleSound;

	[Serialize]
	public ISoundEffect SquadSelectSound;

	[Serialize]
	public ISoundEffect SquadDeselectSound;

	[Serialize]
	public ISoundEffect AddSquadTargetSound;

	[Serialize]
	public ISoundEffect RemoveSquadTargetSound;

	[Serialize]
	public CircleRenderer TentativeCrewCircle;

	[Serialize]
	public CircleRenderer SelectedCrewCircle;

	[Serialize]
	public CircleRenderer SquadCrewCircle;

	[Serialize]
	public CircleRenderer SquadCrewDimCircle;

	[Serialize]
	public CappedLine TentativeCrewLine;

	[Serialize]
	public CappedLine SelectedCrewLine;

	[Serialize]
	public CappedLine SquadCrewLine;

	[Serialize]
	public CappedLine SquadCrewDimLine;

	[Serialize]
	public NineSlice TentativeSquadNineSlice;

	[Serialize]
	public NineSlice SelectedSquadNineSlice;

	[Serialize]
	public CappedLine TentativeCrewPathLine;

	[Serialize]
	public CappedLine SelectedCrewPathLine;

	[Serialize]
	public float CrewPathLineUSpeed;

	[Serialize]
	public ISprite RoleSprite;

	[Serialize]
	public ISprite RoleCursorSprite;

	[Serialize]
	public CappedLine RoleDragLine;

	[Serialize]
	public ISprite PriorityDisableSprite;

	[Serialize]
	public MirrorLineRules MirrorLine;

	[Serialize]
	public ISprite MirrorOffSprite;

	[Serialize]
	public ISprite MirrorOnSprite;

	[Serialize]
	public Color CrewHighlightDimColor;

	[Serialize]
	public ISprite CrewHighlightSprite;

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
	public NineSlice SetCrewRoleNineSlice;

	[Serialize]
	public NineSlice AlreadySetCrewRoleNineSlice;

	[Serialize]
	public ISprite RandomizeCrewIcon;

	[Serialize]
	public ISprite FavoriteSprite;

	[Serialize]
	public ISprite FavoriteUnderlaySprite;

	[Serialize]
	public CappedLine TargetLineDim;

	[Serialize]
	public CappedLine TargetLineFull;

	[Serialize]
	public CappedLine TargetLineSelected;

	[Serialize]
	public CappedLine TentativeTargetLine;

	[Serialize]
	public float TargetLineUSpeed;

	[Serialize]
	public ISprite CrewOverlayIcon;

	[Serialize]
	public ISprite CrewOverlayIconBackgroundSprite;

	[Serialize]
	public Color SourceOverlayDimColor;

	[Serialize]
	public Range<Color> SourceOverlayPulsingColorRange;

	[Serialize]
	public Time SourceOverlayPulseInterval;

	[Serialize]
	public Color SourceOverlaySelectedColor;

	[Serialize]
	public Color TargetOverlayDimColor;

	[Serialize]
	public Range<Color> TargetOverlayPulsingColorRange;

	[Serialize]
	public Time TargetOverlayPulseInterval;

	[Serialize]
	public Color TargetOverlaySelectedColor;
}
