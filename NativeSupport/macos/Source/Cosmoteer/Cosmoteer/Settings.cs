using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Backgrounds;
using Cosmoteer.Codex;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Build.Stats;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer;

/// <summary>
/// Persists and manages the various game-specific user settings.
/// </summary>
internal static class Settings
{
	public record struct FavoritePartArgs(int Group, string Part, bool IsStackedPart);

	public record struct FavoriteDecalArgs(int Group, FavoriteDecal Decal);

	/// <summary>
	/// Contains the state of a favorite part.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public record struct FavoritePart
	{
		[Serialize]
		public string ID;

		[Serialize(Optional = true)]
		public bool IsStackedPart;

		public FavoritePart(string id, bool isStackedPart)
		{
			ID = id;
			IsStackedPart = isStackedPart;
		}

		[ObjectTextConstructor]
		private FavoritePart(ObjectTextSerializer s, IOTNode node)
		{
			ID = null;
			IsStackedPart = false;
			if (node is OTFieldNode fieldNode)
			{
				ID = s.Read<string>(fieldNode);
				return;
			}
			object boxed = this;
			s.ReflectiveRead(node, boxed);
			this = (FavoritePart)boxed;
		}
	}

	/// <summary>
	/// Contains the state of a favorite decal.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public record struct FavoriteDecal(ID<Decal> ID, IntVector2 Rot0Size, bool Invert) : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>
	{
		[Serialize]
		public ID<Decal> ID = ID;

		[Serialize(Optional = true)]
		public IntVector2 Rot0Size = Rot0Size;

		[Serialize(Optional = true)]
		public bool Invert = Invert;

		[ObjectTextConstructor]
		public FavoriteDecal(ObjectTextSerializer s, IOTNode node)
			: this(default, IntVector2.Zero, Invert: false)
		{
			if (node is OTFieldNode f)
			{
				ID = s.Read<ID<Decal>>(f);
				return;
			}
			ID = s.ReadFromPath<ID<Decal>>(node, "ID");
			Rot0Size = s.ReadOptionalFromPath(node, "Rot0Size", IntVector2.Zero);
			Invert = s.ReadOptionalFromPath(node, "Invert", defaultValue: false);
		}

		/// <summary>
		/// Writes this object to the specified destination object.
		/// </summary>
		void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode dest, ProgressTracker? progressTracker, MemberInfo? member)
		{
			OTNode.MakeAtPath(ref dest, "ID");
			s.WriteToPath(dest, "ID", ID);
			s.WriteToPath(dest, "Rot0Size", Rot0Size);
			s.WriteToPath(dest, "Invert", Invert);
		}

		[CompilerGenerated]
		public readonly void Deconstruct(out ID<Decal> ID, out IntVector2 Rot0Size, out bool Invert)
		{
			ID = this.ID;
			Rot0Size = this.Rot0Size;
			Invert = this.Invert;
		}
	}

	public static readonly Time MIN_AUTO_SAVE_INTERVAL = Time.FromMinutes(1.0);

	public const int MIN_AUTO_SAVES_TO_KEEP = 1;

	public const int MIN_QUICK_SAVES_TO_KEEP = 1;

	public const int MIN_LOST_SHIPS_TO_KEEP = 1;

	public static readonly IntVector2 DPI_125_MIN_RESOLUTION = new IntVector2(1699, 900);

	public static readonly IntVector2 DPI_150_MIN_RESOLUTION = new IntVector2(1920, 1080);

	public static readonly IntVector2 DPI_175_MIN_RESOLUTION = new IntVector2(2240, 1260);

	public static readonly IntVector2 DPI_200_MIN_RESOLUTION = new IntVector2(2560, 1440);

	public static readonly IntVector2 DPI_250_MIN_RESOLUTION = new IntVector2(3200, 1800);

	public static readonly IntVector2 DPI_300_MIN_RESOLUTION = new IntVector2(3840, 2160);

	private static DpiScaleMode? p_dpiScaleMode;

	/// <summary>
	/// The set of parts and doors that have been favorited by the player.
	/// </summary>
	[Setting(Name = "FavoriteParts")]
	private static Dictionary<int, List<FavoritePart>> s_favoriteParts = new Dictionary<int, List<FavoritePart>>();

	/// <summary>
	/// The set of decals that have been favorited by the player.
	/// </summary>
	[Setting(Name = "FavoriteDecals")]
	private static Dictionary<int, List<FavoriteDecal>> s_favoriteDecals = new Dictionary<int, List<FavoriteDecal>>();

	[Setting]
	public static Dictionary<ID<StatToggleButtonRules>, bool> BuildStatToggleStates = new Dictionary<ID<StatToggleButtonRules>, bool>();

	/// <summary>
	/// Gets or sets the last version of the app that the player used.
	/// </summary>
	[Setting]
	public static string? LastGameVersion { get; set; }

	/// <summary>
	/// Gets or sets whether this is the first time the game is booted. (Will be set to false after booting.)
	/// </summary>
	[Setting]
	public static bool IsFirstBoot { get; set; } = true;

	/// <summary>
	/// Gets or sets the initial state to show when starting the application.
	/// </summary>
	[Setting]
	public static GameApp.InitialState InitState { get; set; } = GameApp.InitialState.MainMenu;

	/// <summary>
	/// Gets or sets the language in which the user interface will be displayed.
	/// </summary>
	[Setting]
	public static string? Language { get; set; }

	/// <summary>
	/// Gets or sets whether the mouse cursor is locked to the game window.
	/// </summary>
	[Setting]
	public static bool LockCursor { get; set; }

	/// <summary>
	/// Gets or sets whether and how the view will pan when the player puts the mouse cursor at the edge of the screen.
	/// </summary>
	[Setting]
	public static EdgePanMode EdgePanMode { get; set; } = EdgePanMode.Analog;

	/// <summary>
	/// Gets or sets the speed at which moving the mouse to the edge of the screen will pan the camera.
	/// </summary>
	[Setting]
	public static float EdgePanSpeed { get; set; } = 15f;

	/// <summary>
	/// Gets or sets the speed at which the arrow keys will pan the camera.
	/// </summary>
	[Setting]
	public static float KeyboardPanSpeed { get; set; } = 15f;

	/// <summary>
	/// Gets or sets the speed at which the view will zoom in and out when using the plus and minus keyboard buttons.
	/// </summary>
	[Setting]
	public static float KeyboardZoomSpeed { get; set; } = 10f;

	/// <summary>
	/// Gets or sets the speed at which the camera will rotate when using the keyboard.
	/// </summary>
	[Setting]
	public static Angle KeyboardRotSpeed { get; set; } = Angle.FromDegrees(90f);

	/// <summary>
	/// Gets or sets whether the player can zoom the view using the mouse wheel.
	/// </summary>
	[Setting]
	public static bool EnableMouseWheelZoom { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the mouse wheel should zoom in the opposite direction.
	/// </summary>
	[Setting]
	public static bool InvertMouseWheelZoom { get; set; } = false;

	/// <summary>
	/// Gets or sets the speed at which the view will zoom in and out when using the mouse wheel.
	/// </summary>
	[Setting]
	public static float MouseWheelZoomSpeed { get; set; } = 1.12f;

	/// <summary>
	/// Gets or sets whether using the mouse wheel to zoom should zoom in-and-out at the cursor location as opposed to the center of the screen.
	/// </summary>
	[Setting]
	public static bool MouseWheelZoomAtCursor { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the camera should automatically track the movement of any on-screen ships.
	/// </summary>
	[Setting]
	public static bool AutoTrackOnScreenShips { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the focusing on a ship will cause the view to "stick" to it until the view is moved outside of the ship's circle.
	/// </summary>
	[Setting]
	public static bool StickyFocus { get; set; } = true;

	/// <summary>
	/// Gets or sets which DPI scaling option should be used.
	/// </summary>
	[Setting]
	public static DpiScaleMode DpiScaleMode
	{
		get
		{
			Dictionary<IntVector2, DpiScaleMode>? dpiScaleModePerResolution = DpiScaleModePerResolution;
			if (dpiScaleModePerResolution != null && dpiScaleModePerResolution.TryGetValue(App.Window.Size, out var resDpiScaleMode))
			{
				return resDpiScaleMode;
			}
			if (!p_dpiScaleMode.HasValue)
			{
				p_dpiScaleMode = DpiScaleMode.Dpi100;
				for (int i = 5; i > 0; i--)
				{
					if (IsDpiScaleAllowedForResolution((DpiScaleMode)i, App.Window.Size))
					{
						p_dpiScaleMode = (DpiScaleMode)(i - 1);
						break;
					}
				}
			}
			return p_dpiScaleMode.Value;
		}
		set
		{
			p_dpiScaleMode = (DpiScaleMode)Mathx.Clamp((int)value, 0, 6);
			if (DpiScaleModePerResolution == null)
			{
				DpiScaleModePerResolution = new Dictionary<IntVector2, DpiScaleMode>();
			}
			DpiScaleModePerResolution[App.Window.Size] = p_dpiScaleMode.Value;
			ApplyDpiScaling();
		}
	}

	/// <summary>
	/// Gets or sets a dictionary containing the DpiScaleMode to use for any given resolution.
	/// </summary>
	[Setting]
	public static Dictionary<IntVector2, DpiScaleMode>? DpiScaleModePerResolution { get; set; }

	/// <summary>
	/// Gets or sets whether backgrounds are animated.
	/// </summary>
	[Setting]
	public static bool AnimateBackgrounds { get; set; } = true;

	/// <summary>
	/// Gets or sets the style of the background grid.
	/// </summary>
	[Setting]
	public static GridRenderer.GridStyle BackgroundGridStyle { get; set; } = GridRenderer.GridStyle.Crosses;

	/// <summary>
	/// Gets or sets whether fancy normal-mapped lighting is enabled.
	/// </summary>
	[Setting]
	public static bool FancyLighting { get; set; } = true;

	/// <summary>
	/// Gets or sets whether fancy particles effects are rendered.
	/// </summary>
	[Setting]
	public static bool FancyParticles { get; set; } = true;

	/// <summary>
	/// Gets or sets whether fancy user interface visual effects are rendered.
	/// </summary>
	[Setting]
	public static bool FancyUIEffects { get; set; } = true;

	/// <summary>
	/// Gets or sets whether fancy nebula effects are rendered.
	/// </summary>
	[Setting]
	public static bool FancyNebulas { get; set; } = true;

	/// <summary>
	/// Gets or sets whether uncompressed textures will be used.
	/// </summary>
	[Setting]
	public static bool UncompressedTextures { get; set; } = false;

	/// <summary>
	/// Gets or sets the scale at which the gameplay objects will be rendered.
	/// </summary>
	[Setting]
	public static float ResolutionScale { get; set; } = 1.25f;

	/// <summary>
	/// Gets or sets the scale at which planet textures will be generated.
	/// </summary>
	[Setting]
	public static float PlanetResolutionScale { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the target framerate which will cause the game to slow down to meet it.
	/// </summary>
	[Setting]
	public static FpsTargetMode TargetFps { get; set; } = FpsTargetMode.FpsTarget30;

	/// <summary>
	/// Gets or sets the index of the post shader to use.
	/// </summary>
	[Setting]
	public static int PostShaderIndex { get; set; }

	/// <summary>
	/// Gets or sets whether the user should be able to deselect all of their ships.
	/// </summary>
	[Setting]
	public static bool AllowShipDeselection { get; set; } = false;

	/// <summary>
	/// Gets or sets whether the user should have to hold the Ctrl key to select parts.
	/// </summary>
	[Setting]
	public static bool CtrlSelectsParts { get; set; } = true;

	/// <summary>
	/// Gets or sets whether collision avoidance should be enabled by default when issuing commands.
	/// </summary>
	[Setting]
	public static bool EnableCollisionAvoidance { get; set; } = true;

	/// <summary>
	/// Gets or sets whether hazard avoidance should be enabled by default when issuing commands.
	/// </summary>
	[Setting]
	public static bool EnableHazardAvoidance { get; set; } = true;

	/// <summary>
	/// Gets or sets whether arrival time matching should be enabled by default when issuing commands.
	/// </summary>
	[Setting]
	public static bool EnableArrivalMatching { get; set; } = true;

	/// <summary>
	/// Gets or sets whether a ship's crew should be automatically recalled when moving a long distance.
	/// </summary>
	[Setting]
	public static bool AutoRecallCrew { get; set; } = true;

	/// <summary>
	/// Gets or sets whether blueprint mode should be used by default when opening the build toolbox.
	/// </summary>
	[Setting]
	public static bool PreferBlueprintMode { get; set; } = false;

	/// <summary>
	/// Gets or sets whether the game should be automatically paused when the player opens the blueprints panel.
	/// </summary>
	[Setting]
	public static bool BlueprintAutoPause { get; set; } = true;

	/// <summary>
	/// Gets or sets whether invalid blueprints will be shown in red.
	/// </summary>
	[Setting]
	public static bool ShowInvalidBlueprints { get; set; } = true;

	/// <summary>
	/// Gets or sets whether a warning should be shown for any missing part categories.
	/// </summary>
	[Setting]
	public static bool ShowMissingPartsWarning { get; set; } = true;

	/// <summary>
	/// Gets or sets whether red X's will be displayed over any parts that will be automatically removed.
	/// </summary>
	[Setting]
	public static bool ShowAutoRemovedParts { get; set; } = true;

	/// <summary>
	/// Gets or sets whether red X's will be displayed over any decals that will be automatically removed.
	/// </summary>
	[Setting]
	public static bool ShowAutoRemovedDecals { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the view should automatically rotate to match the selected ship when the player opens the build panel.
	/// </summary>
	[Setting]
	public static bool BuildAutoRotate { get; set; } = true;

	/// <summary>
	/// Gets or sets whether ship interiors should be shown automatically when entering build mode.
	/// </summary>
	[Setting]
	public static bool BuildAutoInteriors { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the view should automatically rotate to match the selected ship when the player opens the paint panel.
	/// </summary>
	[Setting]
	public static bool PaintAutoRotate { get; set; } = true;

	/// <summary>
	/// Gets or sets whether, when adding a decal to a ship, existing decals may be overwritten.
	/// </summary>
	[Setting]
	public static bool PaintAllowOverwrite { get; set; } = true;

	/// <summary>
	/// Gets or sets whether, when adding a part to a ship, existing parts may be overwritten.
	/// </summary>
	[Setting]
	public static bool BuildAllowOverwrite { get; set; } = true;

	/// <summary>
	/// Gets or sets whether, when adding a part to a ship, doors will be automatically added as well.
	/// </summary>
	[Setting]
	public static bool BuildAutoDoors { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the player should be required to hold a key to confirm deconstruction of parts that only give partial refund.
	/// </summary>
	[Setting]
	public static bool RequirePartialRefundConfirmation { get; set; } = true;

	/// <summary>
	/// Gets or sets whether build mode will display the paths to the nearest crew and resource sources.
	/// </summary>
	[Setting]
	public static bool BuildShowNearestPaths { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the player should be prevented from building when they will not have sufficient command points.
	/// </summary>
	[Setting]
	public static bool BuildAllowInsufficientCommand { get; set; }

	/// <summary>
	/// Gets or sets whether clicking the construct "make it so" button will exit build mode or just blueprint mode.
	/// </summary>
	[Setting]
	public static bool ConstructExitsBuild { get; set; }

	/// <summary>
	/// Gets or sets whether the view should automatically rotate to match the selected ship when the player opens the crew panel.
	/// </summary>
	[Setting]
	public static bool CrewAutoRotate { get; set; } = true;

	/// <summary>
	/// Gets or sets whether crew paths should be shown when selected.
	/// </summary>
	[Setting]
	public static bool ShowCrewPaths { get; set; } = true;

	/// <summary>
	/// Gets or sets whether crew homes should be shown when selected.
	/// </summary>
	[Setting]
	public static bool ShowCrewHomes { get; set; } = true;

	/// <summary>
	/// Gets or sets whether we should show crew assignment for unselected crew.
	/// </summary>
	[Setting]
	public static bool ShowUnselectedCrewAssignment { get; set; } = true;

	/// <summary>
	/// Gets or sets the list of default crew roles that will be used for newly-created ships.
	/// </summary>
	[Setting]
	public static List<Role>? DefaultRoles { get; set; }

	/// <summary>
	/// Gets or sets whether the view should automatically rotate to match the selected ship when the player opens the resources panel.
	/// </summary>
	[Setting]
	public static bool ResourcesAutoRotate { get; set; } = true;

	/// <summary>
	/// Gets or sets whether tile quantities should be displayed in the resources UI.
	/// </summary>
	[Setting]
	public static bool ShowResourceCounts { get; set; } = true;

	/// <summary>
	/// Gets or sets whether scheduled resource transfers should be displayed in the resources UI.
	/// </summary>
	[Setting]
	public static bool ShowResourceTransfers { get; set; } = true;

	/// <summary>
	/// Gets or sets whether scheduled construction resource transfers should be displayed in the build UI.
	/// </summary>
	[Setting]
	public static bool ShowConstructionResourceDeliveries { get; set; } = true;

	/// <summary>
	/// Gets or sets whether all resource types should be shown in the resources panel.
	/// </summary>
	[Setting]
	public static bool ShowAllResourceTypes { get; set; }

	/// <summary>
	/// Gets or sets whether we should show unselected resource assignments.
	/// </summary>
	[Setting]
	public static bool ShowUnselectedResourceAssignment { get; set; } = true;

	/// <summary>
	/// Gets or sets the number of rows of parts in the parts list.
	/// </summary>
	[Setting]
	public static int RowsOfParts { get; set; } = 1;

	/// <summary>
	/// Gets or sets whether, when the hand tool is used to grab a part, corridors will be left behind in its place.
	/// </summary>
	[Setting]
	public static bool GrabLeavesCorridors { get; set; } = true;

	/// <summary>
	/// Gets or sets whether, when rebuilding an individual part, any destroyed doors connecting to that part will be rebuilt as well.
	/// </summary>
	[Setting]
	public static bool RepairAutoDoors { get; set; } = true;

	/// <summary>
	/// Gets or sets whether blueprint changes should be discarded when canceling construction.
	/// </summary>
	[Setting]
	public static bool DiscardBlueprintsWhenCanceling { get; set; } = true;

	/// <summary>
	/// Gets or sets whether tooltips will be shown when pausing the mouse cursor over a ship part.
	/// </summary>
	[Setting]
	public static bool PartToolTips { get; set; } = true;

	/// <summary>
	/// Gets or sets whether Adjust Range &amp; Arc edits all selected eligible weapons by default.
	/// </summary>
	[Setting]
	public static bool AdjustWeaponCoverageEditAll { get; set; }

	/// <summary>
	/// Gets or sets whether Adjust Range &amp; Arc uses integer metre and degree snapping by default.
	/// </summary>
	[Setting]
	public static bool AdjustWeaponCoverageIntegerSnapping { get; set; } = true;

	/// <summary>
	/// Gets or sets whether part stats should be shown by default in part tooltips.
	/// </summary>
	[Setting]
	public static bool PartToolTipsDefaultToStats
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				PartToolTipsDefaultToStatsChanged?.Invoke(null, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether holding shift is required to click and drag favorited parts and decals
	/// </summary>
	[Setting]
	public static bool ShiftClickToDragPartsAndDecals { get; set; }

	/// <summary>
	/// Gets or sets whether the secondary tooltips will be shown, when relevant.
	/// </summary>
	[Setting]
	public static bool SecondaryToolTips { get; set; }

	/// <summary>
	/// Whether the names of crew marked 'favorite' will be displayed on cursor proximity.
	/// </summary>
	[Setting]
	public static bool ShowFavoriteCrewNamesOnHover { get; set; } = true;

	/// <summary>
	/// Whether the deaths of crew marked 'favorite' will be logged in the chat box.
	/// </summary>
	[Setting]
	public static bool LogFavoriteCrewDeaths { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the game will automatically save at regular intervals.
	/// </summary>
	[Setting]
	public static bool AutoSave { get; set; } = true;

	/// <summary>
	/// Gets or sets the maximum number of auto-save files to keep.
	/// </summary>
	[Setting]
	public static int AutoSavesToKeep
	{
		get;
		set
		{
			field = Mathx.Max(value, 1);
		}
	} = 25;

	/// <summary>
	/// Gets or sets the maximum number of quick-save files to keep.
	/// </summary>
	[Setting]
	public static int QuickSavesToKeep
	{
		get;
		set
		{
			field = Mathx.Max(value, 1);
		}
	} = 25;

	/// <summary>
	/// Gets or sets the amount of time that needs to elapse before the game is automatically saved.
	/// </summary>
	[Setting]
	public static Time AutoSaveInterval
	{
		get;
		set
		{
			field = Mathx.Max(value, MIN_AUTO_SAVE_INTERVAL);
		}
	} = Time.FromMinutes(10.0);

	/// <summary>
	/// Gets or sets whether ships with unsaved design changes should be automatically saved to the Lost Ships folder.
	/// </summary>
	[Setting]
	public static bool SaveLostShips { get; set; } = true;

	/// <summary>
	/// Gets or sets the maximum number of lost ship files to keep.
	/// </summary>
	[Setting]
	public static int LostShipsToKeep
	{
		get;
		set
		{
			field = Mathx.Max(value, 1);
		}
	} = 25;

	/// <summary>
	/// Gets or sets whether the game will automatically save before every FTL jump.
	/// </summary>
	[Setting]
	public static bool FtlAutoSave { get; set; } = true;

	/// <summary>
	/// Gets or sets what resources will be displayed during gameplay.
	/// </summary>
	[Setting]
	public static ResourceDisplayMode ResourceDisplayMode { get; set; } = ResourceDisplayMode.Context;

	/// <summary>
	/// Gets or sets whether the on-ship indicators (i.e., no-ammo, co-crew, etc...) should be shown.
	/// </summary>
	[Setting]
	public static bool ShowOnShipIndicators { get; set; } = true;

	/// <summary>
	/// Gets or sets whether ship blips are shown when zoomed out.
	/// </summary>
	[Setting]
	public static bool ShowZoomedOutBlips { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the blips are shown for ships that are off-screen.
	/// </summary>
	[Setting]
	public static bool ShowOffScreenBlips { get; set; } = true;

	/// <summary>
	/// Gets or sets whether breadcrumb trails are shown for the player's ships in career mode.
	/// </summary>
	[Setting]
	public static bool ShowBreadcrumbTrails { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the game will be automatically paused when the window loses focus.
	/// </summary>
	[Setting]
	public static bool AutoPauseOnLostFocus { get; set; } = true;

	/// <summary>
	/// Gets or sets the speed to which the game will slow down (but never speed up) when an enemy is spotted in career mode.
	/// Set to zero to pause instead of slowing, or positive infinity to disable.
	/// </summary>
	[Setting]
	public static float AutoSlowWhenEnemySpotted { get; set; } = 1f;

	/// <summary>
	/// Gets or sets whether some in-game actions should cause the screen to shake.
	/// </summary>
	[Setting]
	public static bool ScreenShake { get; set; } = true;

	/// <summary>
	/// Gets or sets whether resource nuggets dots should show
	/// </summary>
	[Setting]
	public static bool NuggetsDots { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the user interface is animated.
	/// </summary>
	[Setting]
	public static bool UIAnimations { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the midpoint focus widget ("eye" icon) should be shown for attack commands.
	/// </summary>
	[Setting]
	public static bool ShowMidpointFocusWidget { get; set; } = true;

	/// <summary>
	/// Gets or sets the default format to use when saving screenshots.
	/// </summary>
	[Setting]
	public static ImageFileFormat DefaultScreenshotFormat { get; set; } = ImageFileFormat.Jpeg;

	/// <summary>
	/// Gets or sets whether, when pressing alt-enter, the window will toggle between windowed and borderless windowed as opposed to windowed and fulls screen.
	/// </summary>
	[Setting]
	public static bool PreferBorderlessWindowToggle { get; set; } = false;

	/// <summary>
	/// Gets or sets the factor by which all sounds are multiplied.
	/// </summary>
	[Setting]
	public static float MasterVolume
	{
		get;
		set
		{
			field = value;
			ApplyMasterVolume();
		}
	} = 0.5f;

	/// <summary>
	/// Gets or sets the factor by which all in-game sounds are multiplied.
	/// </summary>
	[Setting]
	public static float EffectsVolume
	{
		get;
		set
		{
			field = value;
			ApplyEffectsVolume();
		}
	} = 1f;

	/// <summary>
	/// Gets or sets the factor by which all music multiplied.
	/// </summary>
	[Setting]
	public static float MusicVolume
	{
		get;
		set
		{
			field = value;
			ApplyMusicVolume();
		}
	} = 0.72f;

	/// <summary>
	/// Gets or sets the factor by which all user interface sounds are multiplied.
	/// </summary>
	[Setting]
	public static float InterfaceVolume
	{
		get;
		set
		{
			field = value;
			ApplyInterfaceVolume();
		}
	} = 0.82f;

	/// <summary>
	/// Gets or sets whether the game should mute itself when the window doesn't have input focus.
	/// </summary>
	[Setting]
	public static bool MuteWhenUnfocused { get; set; }

	/// <summary>
	/// Gets or sets whether to silence audio ping sounds for allys
	/// </summary>
	[Setting]
	public static bool PlayFriendlyPings { get; set; } = true;

	/// <summary>
	/// Gets or sets whether to silence audio ping sounds for enemies
	/// </summary>
	[Setting]
	public static bool PlayEnemyPings { get; set; } = true;

	/// <summary>
	/// Gets or sets whether in-game tutorials should be displayed.
	/// </summary>
	[Setting]
	public static bool ShowTutorials { get; set; } = true;

	/// <summary>
	/// Gets or sets whether resource nuggets should be automatically collected.
	/// </summary>
	[Setting]
	public static bool AutoCollectNuggets { get; set; } = true;

	/// <summary>
	/// Gets or sets the default paint scheme to use when creating a new ship.
	/// </summary>
	[Setting]
	public static PaintScheme? DefaultPaintScheme { get; set; }

	/// <summary>
	/// Gets the list of paint schemes that the player has saved.
	/// </summary>
	[Setting]
	public static List<PaintScheme> PaintSchemes { get; set; } = new List<PaintScheme>();

	/// <summary>
	/// Gets or sets the default tool to select when opening build mode.
	/// </summary>
	[Setting]
	public static DefaultBuildTool DefaultBuildTool { get; set; } = DefaultBuildTool.Grab;

	/// <summary>
	/// Gets or sets the default tool to select when opening a decal tab of paint mode.
	/// </summary>
	[Setting]
	public static DefaultDecalTool DefaultDecalTool { get; set; } = DefaultDecalTool.Grab;

	/// <summary>
	/// Gets or sets the dictionary containing the state of each tutorial page.
	/// </summary>
	[Setting]
	public static Dictionary<string, CodexPageState> CodexPageStates { get; set; } = new Dictionary<string, CodexPageState>();

	/// <summary>
	/// Gets or sets whether dialog background dimming should be turned off.
	/// </summary>
	[Setting]
	public static bool DontDimDialogBackgrounds
	{
		get
		{
			return DialogBase.GlobalBackgroundColorScale.A <= 0f;
		}
		set
		{
			DialogBase.GlobalBackgroundColorScale = (value ? Color.Zero : Color.White);
		}
	}

	/// <summary>
	/// Gets or sets whether ship blueprints should subtly flicker.
	/// </summary>
	[Setting]
	public static bool DontFlickerBlueprints { get; set; }

	/// <summary>
	/// Gets or sets whether ship redprints should flash.
	/// </summary>
	[Setting]
	public static bool DontFlashRedprints { get; set; }

	/// <summary>
	/// Gets or sets the color applied to UI associated with the player's ships, or null to use the default player color.
	/// </summary>
	[Setting]
	public static Color? PlayerColor { get; set; } = null;

	/// <summary>
	/// Gets or sets the color applied to UI associated with the enemy's ships, or null to use the default enemy color.
	/// </summary>
	[Setting]
	public static Color? EnemyColor { get; set; } = null;

	/// <summary>
	/// Gets or sets the color applied to UI associated with allys that are player owned, or null to use the default ally color.
	/// </summary>
	[Setting]
	public static Color? AllyColor { get; set; } = null;

	/// <summary>
	/// Gets or sets the color applied to the UI associated with neutral ships, or null to use the default neutral color.
	/// </summary>
	[Setting]
	public static Color? NeutralColor { get; set; } = null;

	/// <summary>
	/// Gets or sets whether the minimap should be rotated with the main view.
	/// </summary>
	[Setting]
	public static bool RotateMinimap { get; set; } = true;

	/// <summary>
	/// Gets or sets how the miniview should behave when in combat.
	/// </summary>
	[Setting]
	public static MiniviewCombatMode MiniviewInCombatMode { get; set; } = MiniviewCombatMode.Auto;

	/// <summary>
	/// Gets or sets how the miniview should behave when not in combat.
	/// </summary>
	[Setting]
	public static MiniviewNonCombatMode MiniviewNotInCombatMode { get; set; } = MiniviewNonCombatMode.Auto;

	/// <summary>
	/// Gets or sets whether the miniview's rotation is locked to the tracked ship.
	/// </summary>
	[Setting]
	public static bool MiniviewLockRotation { get; set; }

	/// <summary>
	/// Gets or sets the size of the miniview.
	/// </summary>
	[Setting]
	public static float? MiniviewSize { get; set; }

	/// <summary>
	/// Gets or sets whether ship interiors should be shown.
	/// </summary>
	[Setting]
	public static bool ShowInteriors { get; set; }

	/// <summary>
	/// Gets or sets whether commands for all ships, not just the currently-selected ships, should be shown.
	/// </summary>
	[Setting]
	public static bool ShowAllCommands { get; set; }

	/// <summary>
	/// Gets or sets whether command widgets should always be shown.
	/// </summary>
	[Setting]
	public static bool AlwaysShowCommandWidgets { get; set; }

	/// <summary>
	/// Gets or sets whether the health and status bars for the selected parts will be displayed.
	/// </summary>
	[Setting]
	public static bool ShowSelectedPartStatusBars { get; set; } = true;

	/// <summary>
	/// Gets or sets the <see cref="T:Cosmoteer.VelocityIndicatorDisplayMode" />.
	/// </summary>
	[Setting]
	public static VelocityIndicatorDisplayMode VelocityIndicatorDisplayMode { get; set; } = VelocityIndicatorDisplayMode.DirectControl;

	/// <summary>
	/// Gets or sets whether the crew lines from crew to ship should be shown.
	/// </summary>
	[Setting]
	public static bool ShowSpaceCrewLines { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the resource lines from nugget to ship should be shown.
	/// </summary>
	[Setting]
	public static bool ShowResourcePickupLines { get; set; } = true;

	/// <summary>
	/// Gets or sets if the game pauses when NPC dialogue opens, because the dialogue changes dynamically over time
	/// </summary>
	[Setting]
	public static bool PauseOnOpenDialogueWithEnemy { get; set; } = true;

	/// <summary>
	/// Gets or sets if the game pauses when you get hailed.  Ideal for players who don't want to miss the option to dialogue when it comes up.
	/// </summary>
	[Setting]
	public static bool PauseWhenHailedByEnemy { get; set; } = false;

	/// <summary>
	/// Gets or sets whether attack commands will use ship-relative attack angles by default.
	/// </summary>
	[Setting]
	public static bool PreferWorldRelativeAttackAngle { get; set; }

	/// <summary>
	/// Gets or sets whether follow commands will use world-relative follow angles by default.
	/// </summary>
	[Setting]
	public static bool PreferWorldRelativeFollowAngle { get; set; }

	/// <summary>
	/// Gets or sets whether weapon control should be enabled in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlEnableWeapons { get; set; } = true;

	/// <summary>
	/// Gets or sets whether aim assist is enabled in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlAimAssist { get; set; } = true;

	/// <summary>
	/// Gets or sets whether ships should automatically brake when in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlAutoBrake { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the ship should automatically rotate to face the mouse cursor.
	/// </summary>
	[Setting]
	public static bool DirectControlAutoFaceCursor { get; set; }

	/// <summary>
	/// Gets or sets whether the view should "follow" the mouse cursor when in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlViewFollowsCursor { get; set; }

	/// <summary>
	/// Gets or sets whether the camera should automatically rotate with the ship in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlAutoRotateView { get; set; }

	/// <summary>
	/// Gets or sets whether the camera should be able to be moved off of the ship with the ship in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlLockCameraToShip { get; set; }

	/// <summary>
	/// Gets or sets whether the camera should automatically zoom based on the cursor's distance from the ship.
	/// </summary>
	[Setting]
	public static bool DirectControlAutoZoomView { get; set; }

	/// <summary>
	/// Gets or sets whether weapon coverage will be shown in direct control mode.
	/// </summary>
	[Setting]
	public static bool DirectControlShowWeaponCoverage { get; set; }

	/// <summary>
	/// Gets or sets whether the ShipLibraryDialog should use large icons.
	/// </summary>
	[Setting]
	public static bool ShipLibraryLargeIcons { get; set; }

	/// <summary>
	/// Gets or sets whether formations will break when reaching attack distance to the enemy.
	/// </summary>
	[Setting]
	public static bool BreakFormationToAttack { get; set; } = true;

	/// <summary>
	/// Gets or sets whether all ships owned by the player should be displayed in the ships list.
	/// </summary>
	[Setting]
	public static bool DisplayAllShips { get; set; }

	/// <summary>
	/// Gets or sets whether the advanced ship commands should be shown.
	/// </summary>
	[Setting]
	public static bool ShowAdvancedCommands { get; set; }

	/// <summary>
	/// Gets or sets the IDs of the mods that should be loaded when the game is launched.
	/// </summary>
	[Setting]
	public static HashSet<AbsolutePath> EnabledMods { get; set; } = new HashSet<AbsolutePath>();

	/// <summary>
	/// Gets or sets whether potentially-incompatible mods should be automatically disabled after upgrading.
	/// </summary>
	[Setting]
	public static bool AutoDisableMods { get; set; } = true;

	/// <summary>
	/// Gets or sets the default email address for the feedback form.
	/// </summary>
	[Setting(WriteToLog = false)]
	public static string? FeedbackEmail { get; set; }

	/// <summary>
	/// Gets or sets the default map size index to use when creating a new creative mode game.
	/// </summary>
	[Setting]
	public static int DefaultCreativeModeMapSize { get; set; }

	/// <summary>
	/// Gets or sets the default flags to use when generating creative mode game simulations.
	/// </summary>
	[Setting]
	public static SimGenerationFlags DefaultCreativeModeSimGenFlags { get; set; } = SimGenerationFlags.None;

	/// <summary>
	/// Gets or sets the default combat difficulty level index to use when creating a new career mode game.
	/// </summary>
	[Setting]
	public static int DefaultCareerModeCombatDifficulty { get; set; } = -1;

	/// <summary>
	/// Gets or sets the default economic difficulty level index to use when creating a new career mode game.
	/// </summary>
	[Setting]
	public static int DefaultCareerModeEconDifficulty { get; set; } = -1;

	/// <summary>
	/// Gets or sets the default map size index to use when creating a new career mode game.
	/// </summary>
	[Setting]
	public static int DefaultCareerModeMapSize { get; set; }

	/// <summary>
	/// Gets or sets the default crew scarcity level index to use when creating a new career mode game.
	/// </summary>
	[Setting]
	public static int DefaultCareerModeCrewScarcity { get; set; } = -1;

	/// <summary>
	/// Gets or sets whether crew construction should be disabled by default when creating a new career mode game.
	/// </summary>
	[Setting]
	public static bool DefaultCareerModeDisableCrewConstruction { get; set; }

	/// <summary>
	/// Gets or sets whether exploration should be disabled by default when creating a new career mode game.
	/// </summary>
	[Setting]
	public static bool DefaultCareerModeDisableExploration { get; set; }

	/// <summary>
	/// Gets or sets whether salvaging should be disabled by default when creating a new career mode game.
	/// </summary>
	[Setting]
	public static bool DefaultCareerModeDisableSalvaging { get; set; }

	/// <summary>
	/// Gets or sets whether nebulas should be disabled by default when creating a new career mode game.
	/// </summary>
	[Setting]
	public static bool DefaultCareerModeDisableNebulas { get; set; }

	/// <summary>
	/// Gets or sets the default starter ship index to use when creating a new career mode game.
	/// </summary>
	[Setting]
	public static int DefaultCareerModeStarterShip { get; set; }

	/// <summary>
	/// Gets or sets the default hostname to use when joining a multiplayer game.
	/// </summary>
	[Setting(WriteToLog = false)]
	public static string? DefaultMPJoinHostname { get; set; }

	/// <summary>
	/// Gets or sets the player overridable name to be used in multiplayer.
	/// </summary>
	[Setting(WriteToLog = false)]
	public static string? PlayerNameOverride
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				PlayerNameOverrideChanged?.Invoke(null, EventArgs.Empty);
			}
		}
	} = null;

	/// <summary>
	/// Gets or sets what colors radar blips will be in multiplayer.
	/// </summary>
	[Setting]
	public static MPBlipColorMode MPBlipColorMode { get; set; } = MPBlipColorMode.FriendAndFoe;

	/// <summary>
	/// Gets or sets whether damage points are shown in multiplayer.
	/// </summary>
	[Setting]
	public static bool MPShowDamagePoints { get; set; } = true;

	/// <summary>
	/// Gets or sets whether desync debugging is enabled.
	/// </summary>
	[Setting]
	public static bool EnableDesyncDebugging { get; set; }

	/// <summary>
	/// Gets or sets the maximum network send rate in kilobytes per second.
	/// </summary>
	[Setting]
	public static long MaxSendRate
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (GameApp.IsNetworkingInitialized)
				{
					ApplyNetworking();
				}
			}
		}
	} = 1000L;

	/// <summary>
	/// Gets or sets the custom rulesets that have been saved by the player.
	/// </summary>
	[Setting]
	public static Dictionary<string, List<CustomRuleset>> CustomRulesets { get; set; } = new Dictionary<string, List<CustomRuleset>>();

	/// <summary>
	/// Gets or sets whether the game should default to LAN instead of Online multiplayer.
	/// </summary>
	[Setting]
	public static bool PreferLAN { get; set; } = false;

	/// <summary>
	/// Gets or sets whether the game should default to LAN instead of Online multiplayer.
	/// </summary>
	[Setting]
	public static LobbyType PreferredLobbyType { get; set; } = LobbyType.CoOp;

	/// <summary>
	/// Gets or sets whether unread news should be displayed to the player on startup.
	/// </summary>
	[Setting]
	public static bool ShowNewsOnStartup { get; set; } = true;

	/// <summary>
	/// Gets or sets whether tips should be displayed to the player on startup.
	/// </summary>
	[Setting]
	public static bool ShowTipsOnStartup { get; set; } = true;

	/// <summary>
	/// Gets a collection containing the IDs of any news articles that have been read by the player.
	/// </summary>
	[Setting]
	public static HashSet<string> ReadNewsArticles { get; set; } = new HashSet<string>();

	/// <summary>
	/// Gets or sets whether news alerts should be shown on the title screen.
	/// </summary>
	[Setting]
	public static bool ShowNewsAlerts { get; set; } = true;

	/// <summary>
	/// Gets a collection containing the IDs of any news alerts that have been hidden by the player.
	/// </summary>
	[Setting]
	public static HashSet<string> HiddenNewsAlerts { get; set; } = new HashSet<string>();

	/// <summary>
	/// Gets or sets the index of the main menu background to use.
	/// </summary>
	[Setting]
	public static int MainMenuBackgroundIndex { get; set; }

	/// <summary>
	/// Gets or sets whether the main menu background should be cycled very time the app is opened.
	/// </summary>
	[Setting]
	public static bool CycleMainMenuBackground { get; set; } = true;

	/// <summary>
	/// Gets or sets the default author name for newly-created ships.
	/// </summary>
	[Setting]
	public static string DefaultAuthorName { get; set; } = "";

	/// <summary>
	/// Gets a collection containing the machine IDs of the players that have been muted.
	/// </summary>
	[Setting(WriteToLog = false)]
	public static HashSet<string> MutedPlayers { get; set; } = new HashSet<string>();

	/// <summary>
	/// Gets a collection containing the machine IDs of the players that have been banned from the local player's games.
	/// </summary>
	[Setting(WriteToLog = false)]
	public static HashSet<string> BannedPlayers { get; set; } = new HashSet<string>();

	/// <summary>
	/// Gets or sets whether the animated GIF recorder should be enabled and recording.
	/// </summary>
	[Setting]
	public static bool EnableGifRecorder { get; set; }

	/// <summary>
	/// Gets or sets the number of seconds of video that will be recorder.
	/// </summary>
	[Setting]
	public static int GifRecorderSeconds { get; set; } = 10;

	/// <summary>
	/// Gets or sets the number of frames per second to record.
	/// </summary>
	[Setting]
	public static int GifRecorderFramerate { get; set; } = 20;

	/// <summary>
	/// Gets or sets the horizontal resolution of the video to record.
	/// </summary>
	[Setting]
	public static int GifRecorderResolution { get; set; } = 480;

	/// <summary>
	/// Gets or sets whether nearby missions should be shown on the HUD.
	/// </summary>
	[Setting]
	public static bool ShowNearbyMissions { get; set; } = true;

	/// <summary>
	/// Gets or sets the number of missions to be displayed on the player's HUD
	/// </summary>
	[Setting]
	public static int DisplayedMissions { get; set; } = 3;

	/// <summary>
	/// Gets or sets whether recording of single-player games is enabled in developer mode.
	/// </summary>
	[Setting]
	public static bool DevModeSPRecording { get; set; }

	/// <summary>
	/// Gets or sets whether the game will be automatically reloaded after a save.
	/// </summary>
	[Setting]
	public static bool DevModeSPRecordingAutoLoad { get; set; }

	/// <summary>
	/// Gets or sets whether a static career seed should be used when in developer mode.
	/// </summary>
	[Setting]
	public static bool DevModeUseStaticCareerSeed { get; set; }

	/// <summary>
	/// Gets or sets the seed to use when DevModeUseStaticCareerSeed is enabled.
	/// </summary>
	[Setting]
	public static ulong DevModeStaticCareerSeed { get; set; }

	/// <summary>
	/// Gets or sets the number of log files that should be kept.
	/// </summary>
	[Setting]
	public static int KeepLogFiles { get; set; } = 10;

	/// <summary>
	/// Gets or sets the number of recording files that should be kept.
	/// </summary>
	[Setting]
	public static int KeepRecFiles { get; set; } = 10;

	/// <summary>
	/// Gets or sets whether the player's previous zoom value should be restored when exiting a ship toolbox.
	/// </summary>
	[Setting]
	public static bool RestoreZoomOnToolboxExit { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the camera should automatically zoom out when making an FTL jump.
	/// </summary>
	[Setting]
	public static bool ZoomOutOnFtl { get; set; } = true;

	/// <summary>
	/// Gets or sets BuildBox load blueprints for paint
	/// </summary>
	[Setting]
	public static bool LoadBlueprintPaint { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for roles
	/// </summary>
	[Setting]
	public static bool LoadBlueprintRoles { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for add or replace roles
	/// </summary>
	[Setting]
	public static bool LoadBlueprintReplaceInsteadOfAdd { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for crew
	/// </summary>
	[Setting]
	public static bool LoadBlueprintCrew { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for resources
	/// </summary>
	[Setting]
	public static bool LoadBlueprintResources { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for flight Info
	/// </summary>
	[Setting]
	public static bool LoadBlueprintsFlightInfo { get; set; }

	/// <summary>
	/// Gets or sets BuildBox load blueprints for Text Info
	/// </summary>
	[Setting]
	public static bool LoadBlueprintTextInfo { get; set; }

	/// <summary>
	/// Invoked when the <see cref="P:Cosmoteer.Settings.PartToolTipsDefaultToStats" /> setting has changed.
	/// </summary>
	public static event EventHandler<EventArgs>? PartToolTipsDefaultToStatsChanged;

	/// <summary>
	/// Invoked when the PlayerNameOverride setting has changed.
	/// </summary>
	public static event EventHandler<EventArgs>? PlayerNameOverrideChanged;

	/// <summary>
	/// Invoked when the player has added a part to their favorites.
	/// </summary>
	public static event EventHandler<FavoritePartArgs>? FavoritePartAdded;

	/// <summary>
	/// Invoked when the player has removed a part from their favorites.
	/// </summary>
	public static event EventHandler<FavoritePartArgs>? FavoritePartRemoved;

	/// <summary>
	/// Invoked when the player has added a decal to their favorites.
	/// </summary>
	public static event EventHandler<FavoriteDecalArgs>? FavoriteDecalAdded;

	/// <summary>
	/// Invoked when the player has removed a decal from their favorites.
	/// </summary>
	public static event EventHandler<FavoriteDecalArgs>? FavoriteDecalRemoved;

	/// <summary>
	/// Gets the current player UI color.
	/// </summary>
	public static Color GetCurrentPlayerColor()
	{
		return PlayerColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultPlayerColor;
	}

	/// <summary>
	/// Gets the current enemy UI color.
	/// </summary>
	public static Color GetCurrentEnemyColor()
	{
		return EnemyColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultEnemyColor;
	}

	/// <summary>
	/// Gets the current enemy UI color.
	/// </summary>
	public static Color GetCurrentAllyColor()
	{
		return AllyColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultAllyColor;
	}

	/// <summary>
	/// Gets the current neutral UI color.
	/// </summary>
	public static Color GetCurrentNeutralColor()
	{
		return NeutralColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultNeutralColor;
	}

	/// <summary>
	/// Reads the game settings from the specified GenericSerialReader.
	/// </summary>
	public static void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		MemberInfo[] members = typeof(Settings).GetMembers(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MemberInfo mi in members)
		{
			PropertyInfo propertyInfo = mi as PropertyInfo;
			if ((object)propertyInfo == null)
			{
				FieldInfo fieldInfo = mi as FieldInfo;
				if ((object)fieldInfo != null)
				{
					_ReadSetting(fieldInfo, fieldInfo.FieldType, (object? value) =>
					{
						fieldInfo.SetValue(null, value);
					});
				}
			}
			else
			{
				_ReadSetting(propertyInfo, propertyInfo.PropertyType, (object? value) =>
				{
					propertyInfo.SetValue(null, value);
				});
			}
		}
		void _ReadSetting(MemberInfo memberInfo, Type type, Action<object?> setValue)
		{
			SettingAttribute attr = memberInfo.GetCustomAttribute<SettingAttribute>();
			if (attr != null)
			{
				string name = attr.Name ?? memberInfo.Name;
				if (reader.HasPath(name))
				{
					object value;
					try
					{
						value = reader.ReadFromPath(name, type);
					}
					catch
					{
						return;
					}
					if (value != null)
					{
						setValue(value);
					}
				}
				else if (App.Preferences.ContainsKey(name))
				{
					setValue(App.Preferences.Get(name));
					App.Preferences.Remove(name);
				}
			}
		}
	}

	/// <summary>
	/// Writes the game settings to the specified GenericSerialWriter.
	/// </summary>
	public static void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		MemberInfo[] members = typeof(Settings).GetMembers(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MemberInfo mi in members)
		{
			PropertyInfo propertyInfo = mi as PropertyInfo;
			if ((object)propertyInfo == null)
			{
				FieldInfo fieldInfo = mi as FieldInfo;
				if ((object)fieldInfo != null)
				{
					_WriteSetting(fieldInfo, fieldInfo.FieldType, () => fieldInfo.GetValue(null));
				}
			}
			else
			{
				_WriteSetting(propertyInfo, propertyInfo.PropertyType, () => propertyInfo.GetValue(null));
			}
		}
		void _WriteSetting(MemberInfo memberInfo, Type type, Func<object?> getValue)
		{
			SettingAttribute attr = memberInfo.GetCustomAttribute<SettingAttribute>();
			if (attr != null)
			{
				string name = attr.Name ?? memberInfo.Name;
				writer.WriteToPath(name, getValue(), type);
			}
		}
	}

	/// <summary>
	/// Should be called when the app is initializing to apply the loaded settings.
	/// </summary>
	public static void ApplySettings()
	{
		if (!UncompressedTextures)
		{
			App.Graphics.Textures.DefaultCompression = CompressionFormat.FullAlpha;
		}
		ApplyDpiScaling();
		ApplyMasterVolume();
		ApplyEffectsVolume();
		ApplyMusicVolume();
		ApplyInterfaceVolume();
		if (GameApp.IsNetworkingInitialized)
		{
			ApplyNetworking();
		}
	}

	/// <summary>
	/// Writes the current settings to the log.
	/// </summary>
	public static void WriteSettingsToLog(string prefix = "")
	{
		PropertyInfo[] properties = typeof(Settings).GetProperties(BindingFlags.Static | BindingFlags.Public);
		foreach (PropertyInfo pi in properties)
		{
			SettingAttribute attr = pi.GetCustomAttribute<SettingAttribute>();
			if (pi.CanRead && attr != null && attr.WriteToLog)
			{
				Logger.Log($"{prefix}{pi.Name}: {pi.GetValue(null)}");
			}
		}
	}

	/// <summary>
	/// Applies the current DPI scaling setting to the global ui scale and cursor scale.
	/// </summary>
	public static void ApplyDpiScaling()
	{
		DpiScaleMode actualMode = DpiScaleMode;
		while (!IsDpiScaleAllowedForResolution(actualMode, App.Window.Size))
		{
			actualMode--;
		}
		float scale = (GuiRoot.GlobalUIScale = actualMode switch
		{
			DpiScaleMode.Dpi100 => 1f, 
			DpiScaleMode.Dpi125 => 1.25f, 
			DpiScaleMode.Dpi150 => 1.5f, 
			DpiScaleMode.Dpi175 => 1.75f, 
			DpiScaleMode.Dpi200 => 2f, 
			DpiScaleMode.Dpi250 => 2.5f, 
			DpiScaleMode.Dpi300 => 3f, 
			_ => throw new ArgumentOutOfRangeException(), 
		});
		App.Window.Cursors.CursorScale = scale;
	}

	/// <summary>
	/// Returns whether the specified DpiScaleMode is allowed to be used with the specified resolution.
	/// </summary>
	public static bool IsDpiScaleAllowedForResolution(DpiScaleMode dpiScaleMode, IntVector2 resolution)
	{
		switch (dpiScaleMode)
		{
		case DpiScaleMode.Dpi100:
			return true;
		case DpiScaleMode.Dpi125:
			if (resolution.X >= DPI_125_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_125_MIN_RESOLUTION.Y;
			}
			return false;
		case DpiScaleMode.Dpi150:
			if (resolution.X >= DPI_150_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_150_MIN_RESOLUTION.Y;
			}
			return false;
		case DpiScaleMode.Dpi175:
			if (resolution.X >= DPI_175_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_175_MIN_RESOLUTION.Y;
			}
			return false;
		case DpiScaleMode.Dpi200:
			if (resolution.X >= DPI_200_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_200_MIN_RESOLUTION.Y;
			}
			return false;
		case DpiScaleMode.Dpi250:
			if (resolution.X >= DPI_250_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_250_MIN_RESOLUTION.Y;
			}
			return false;
		case DpiScaleMode.Dpi300:
			if (resolution.X >= DPI_300_MIN_RESOLUTION.X)
			{
				return resolution.Y >= DPI_300_MIN_RESOLUTION.Y;
			}
			return false;
		default:
			throw new ArgumentOutOfRangeException("dpiScaleMode", dpiScaleMode, null);
		}
	}

	/// <summary>
	/// Applies the MasterVolume setting to the Master audio group's volume.
	/// </summary>
	public static void ApplyMasterVolume()
	{
		if (AudioGroups.IsInitialized)
		{
			AudioGroups.Master.Volume = MasterVolume;
			AudioGroups.Music.Speed = ((MusicVolume * MasterVolume > 0f) ? 1 : 0);
		}
	}

	/// <summary>
	/// Applies the EffectsVolume setting to the Effects audio group's volume.
	/// </summary>
	public static void ApplyEffectsVolume()
	{
		if (AudioGroups.IsInitialized)
		{
			AudioGroups.Effects.Volume = EffectsVolume;
		}
	}

	/// <summary>
	/// Applies the MusicVolume setting to the Music audio group's volume.
	/// </summary>
	public static void ApplyMusicVolume()
	{
		if (AudioGroups.IsInitialized)
		{
			AudioGroups.Music.Volume = MusicVolume;
			AudioGroups.Music.Speed = ((MusicVolume * MasterVolume > 0f) ? 1 : 0);
		}
	}

	/// <summary>
	/// Applies the InterfaceVolume setting to the Interface audio group's volume.
	/// </summary>
	public static void ApplyInterfaceVolume()
	{
		if (AudioGroups.IsInitialized)
		{
			AudioGroups.Interface.Volume = InterfaceVolume;
		}
	}

	/// <summary>
	/// Applies the networking settings.
	/// </summary>
	public static void ApplyNetworking()
	{
		GameApp.Messenger.MaxSendRate = MaxSendRate * 1000;
	}

	/// <summary>
	/// Returns the favorite parts in the specified group.
	/// </summary>
	public static IReadOnlyList<FavoritePart> GetFavoriteParts(int group)
	{
		if (!s_favoriteParts.TryGetValue(group, out List<FavoritePart> favorites))
		{
			s_favoriteParts.Add(group, favorites = new List<FavoritePart>());
		}
		return favorites;
	}

	/// <summary>
	/// Adds the specified part to the player's list of favorite parts.
	/// </summary>
	public static void AddFavoritePart(int group, string part, bool isStackedPart)
	{
		if (!s_favoriteParts.TryGetValue(group, out List<FavoritePart> favorites))
		{
			s_favoriteParts.Add(group, favorites = new List<FavoritePart>());
		}
		FavoritePart data = new FavoritePart(part, isStackedPart);
		if (!favorites.Contains(data))
		{
			favorites.Add(data);
			FavoritePartAdded?.Invoke(null, new FavoritePartArgs(group, part, isStackedPart));
		}
	}

	/// <summary>
	/// Removes the specified part from the player's list of favorite parts.
	/// </summary>
	public static void RemoveFavoritePart(int group, string part, bool isStackedPart)
	{
		if (s_favoriteParts.TryGetValue(group, out List<FavoritePart> favorites) && favorites.Remove(new FavoritePart(part, isStackedPart)))
		{
			if (favorites.Count == 0)
			{
				s_favoriteParts.Remove(group);
			}
			FavoritePartRemoved?.Invoke(null, new FavoritePartArgs(group, part, isStackedPart));
		}
	}

	/// <summary>
	/// Attempts to move the specified favorited part to the specified index.
	/// </summary>
	public static bool TryMoveFavoritePart(int group, string part, bool isStacked, int newIndex)
	{
		if (s_favoriteParts.TryGetValue(group, out List<FavoritePart> favorites))
		{
			int curIndex = favorites.IndexOf(new FavoritePart(part, isStacked));
			if (curIndex >= 0)
			{
				if (newIndex != curIndex)
				{
					favorites.RemoveAt(curIndex);
					favorites.Insert(newIndex, new FavoritePart(part, isStacked));
				}
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part is in any of the player's favorite sets.
	/// </summary>
	public static bool IsPartFavorited(string part, bool isStackedPart, int? exceptGroup = null)
	{
		foreach (var (group, favorites) in s_favoriteParts)
		{
			if (group != exceptGroup && favorites.Contains(new FavoritePart(part, isStackedPart)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the favorite decals in the specified group.
	/// </summary>
	public static IReadOnlyList<FavoriteDecal> GetFavoriteDecals(int group)
	{
		if (!s_favoriteDecals.TryGetValue(group, out List<FavoriteDecal> favorites))
		{
			s_favoriteDecals.Add(group, favorites = new List<FavoriteDecal>());
		}
		return favorites;
	}

	/// <summary>
	/// Adds the specified decal to the player's list of favorite decals.
	/// </summary>
	public static void AddFavoriteDecal(int group, FavoriteDecal decal)
	{
		if (!s_favoriteDecals.TryGetValue(group, out List<FavoriteDecal> favorites))
		{
			s_favoriteDecals.Add(group, favorites = new List<FavoriteDecal>());
		}
		if (!favorites.Contains(decal))
		{
			favorites.Add(decal);
			FavoriteDecalAdded?.Invoke(null, new FavoriteDecalArgs(group, decal));
		}
	}

	/// <summary>
	/// Removes the specified decal from the player's list of favorite decals.
	/// </summary>
	public static void RemoveFavoriteDecal(int group, FavoriteDecal decal)
	{
		if (s_favoriteDecals.TryGetValue(group, out List<FavoriteDecal> favorites) && favorites.Remove(decal))
		{
			if (favorites.Count == 0)
			{
				s_favoriteDecals.Remove(group);
			}
			FavoriteDecalRemoved?.Invoke(null, new FavoriteDecalArgs(group, decal));
		}
	}

	/// <summary>
	/// Attempts to move the specified favorited decal to the specified index.
	/// </summary>
	public static bool TryMoveFavoriteDecal(int group, FavoriteDecal decal, int newIndex)
	{
		if (s_favoriteDecals.TryGetValue(group, out List<FavoriteDecal> favorites))
		{
			int curIndex = favorites.IndexOf(decal);
			if (curIndex >= 0)
			{
				if (newIndex != curIndex)
				{
					favorites.RemoveAt(curIndex);
					favorites.Insert(newIndex, decal);
				}
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified decal is in any of the player's favorite sets.
	/// </summary>
	public static bool IsDecalFavorited(FavoriteDecal decal, int? exceptGroup = null)
	{
		foreach (var (group, favorites) in s_favoriteDecals)
		{
			if (group != exceptGroup && favorites.Contains(decal))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified decal is in any of the player's favorite sets.
	/// </summary>
	public static bool IsDecalFavorited(ID<Decal> decal, int? exceptGroup = null)
	{
		foreach (var (group, favorites) in s_favoriteDecals)
		{
			if (group != exceptGroup && favorites.Any((FavoriteDecal d) => d.ID == decal))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called when the app has finished loading.
	/// </summary>
	public static void OnFinishedLoading()
	{
		ShipRules[] ships = GameApp.Rules.Ships;
		foreach (ShipRules shipRules in ships)
		{
			foreach (List<FavoriteDecal> list in s_favoriteDecals.Values)
			{
				for (int j = 0; j < list.Count; j++)
				{
					FavoriteDecal decal = list[j];
					if (decal.Rot0Size == IntVector2.Zero && shipRules.Roofs.RoofDecals.TryGetValue(decal.ID, out var info))
					{
						decal.Rot0Size = info.DefaultBrushSize;
						list[j] = decal;
					}
					else
					{
						Dictionary<ID<Decal>, Decal>? roofDecalUpgrades = shipRules.Roofs.RoofDecalUpgrades;
						if (roofDecalUpgrades != null && roofDecalUpgrades.TryGetValue(decal.ID, out var upgrade))
						{
							decal.ID = upgrade.ID;
							if (decal.Rot0Size == IntVector2.Zero)
							{
								decal.Rot0Size = upgrade.Rot0Size;
							}
							if (!list.Contains(decal))
							{
								list.Add(decal);
							}
						}
					}
					if (list.IndexOf(decal) < j)
					{
						list.RemoveAt(j);
						j--;
					}
				}
			}
		}
	}
}
