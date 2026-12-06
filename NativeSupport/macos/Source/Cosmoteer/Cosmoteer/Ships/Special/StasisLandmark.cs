using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Text;
using Halfling.Scene2D;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special StasisSpawner component that allows the spawner to function as a globally-visible landmark.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StasisLandmark : ObjectIndicatorSource, IFocusTarget
{
	private static readonly ConditionalWeakTable<StasisSpawner, StasisLandmark> s_spawnerLandmarks = new ConditionalWeakTable<StasisSpawner, StasisLandmark>();

	private static readonly ConditionalWeakTable<SimRoot, List<StasisLandmark>> s_simLandmarks = new ConditionalWeakTable<SimRoot, List<StasisLandmark>>();

	private readonly ITextProvider? _name;

	private readonly StasisLandmarkIcons? _customIcons;

	/// <summary>
	/// Gets the StasisSpawner that owns this StasisLandmark.
	/// </summary>
	public StasisSpawner StasisSpawner { get; }

	/// <summary>
	/// Gets whether this StasisLandmark is a point to which the local player can FTL jump.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsFtlPoint { get; set; }

	/// <summary>
	/// Gets whether this StasisLandmark is a point to which the player can *currently* jump, which is only true if it is discovered.
	/// </summary>
	public bool IsUsableFtlPointForLocalPlayer => IsUsableFtlPointFor(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets or sets whether this StasisLandmark has been discovered by the player.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsDiscovered { get; set; }

	/// <summary>
	/// Returns whether this indicator suppresses auto slow when the player has it in sight, and approaches another enemy
	/// </summary>
	public override bool SuppressFutureAutoSlow => false;

	/// <summary>
	/// Gets the size of the indicator in UI units.
	/// </summary>
	public override float UISize
	{
		get
		{
			float size = base.UISize;
			if (_customIcons != null)
			{
				size /= GameApp.Rules.Game.GameGui.ObjectIndicators.ShipIconGlowShipScale;
			}
			return size;
		}
	}

	/// <summary>
	/// Returns whether this indicator represents an enemy of the player, which may be used for some features such as determining which sound to play when pinged.
	/// </summary>
	public override bool IsEnemy => Sim.Mode.AreEnemies(StasisSpawner.ObjectAllegiance, Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the color of the indicator.
	/// </summary>
	public override Color Color
	{
		get
		{
			if (IsUsableFtlPointForLocalPlayer)
			{
				return Game.Gui.Rules.FtlPointColor;
			}
			if (!Sim.Mode.AreEnemies(StasisSpawner.ObjectAllegiance, Game.LocalPlayerIndex))
			{
				return Settings.GetCurrentNeutralColor();
			}
			return Settings.GetCurrentEnemyColor();
		}
	}

	/// <summary>
	/// Gets the rotation of the icon.
	/// </summary>
	public override Direction IconRotation
	{
		get
		{
			if (_customIcons == null)
			{
				return base.IconRotation;
			}
			return StasisSpawner.Direction - (float)_customIcons.FlightDirection - (float)Sim.Camera.WorldRotation;
		}
	}

	/// <summary>
	/// Gets the color of any text displayed on the indicator.
	/// </summary>
	public override Color TextColor
	{
		get
		{
			Color.ToHSVA(out var h, out var s, out var v, out var a);
			v = 1f;
			return Color.FromHSVA(h, s, v, a);
		}
	}

	/// <summary>
	/// Gets a number used to sort the indicators. Higher numbered indicators will appear on top of lower-numbered indicators.
	/// </summary>
	public override int Sort
	{
		get
		{
			if (Game?.Gui.GetSelectionState() is LocalFtlJumpState && IsValidFtlDestinationForLocalPlayer())
			{
				return int.MaxValue;
			}
			return 1;
		}
	}

	/// <summary>
	/// Gets whether a pulse should be shown for the indicator.
	/// </summary>
	public override bool ShowPulse
	{
		get
		{
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState)
			{
				return IsValidFtlDestinationForLocalPlayer();
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the indicated object should be shown on the minimap.
	/// </summary>
	public override bool ShowOnMinimap => IsDiscovered;

	/// <summary>
	/// Gets the radius around the indicator's location that should be kept within view on the minimap,
	/// or null if it should not be kept within view.
	/// </summary>
	public override float? MinimapRadius => null;

	/// <summary>
	/// Gets whether the indicator should have the default icon.
	/// </summary>
	public override bool HasDefaultIcon => true;

	/// <summary>
	/// Gets whether the indicator's icon should be rendered using the DrawCustomIcon() method.
	/// </summary>
	public override bool HasCustomIcon => true;

	/// <summary>
	/// Gets the sprite to use when displaying the object on the minimap.
	/// </summary>
	public override ISprite MinimapSprite => GameApp.Rules.Game.GameGui.Minimap.NeutralPipSprite;

	/// <summary>
	/// Gets the command context provided by the indicator, or null if it doesn't provide a command context.
	/// </summary>
	public override CommandContext CommandContext => new CommandContext.StasisLandmarkContext(this);

	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldVelocity => Vector2.Zero;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Creates a new StasisLandmark component.
	/// </summary>
	public StasisLandmark(StasisSpawner ss, ITextProvider? name, StasisLandmarkIcons? icons, bool isFtlPoint)
	{
		if (ss == null)
		{
			throw new ArgumentNullException("ss");
		}
		StasisSpawner = ss;
		_name = name;
		_customIcons = icons;
		IsFtlPoint = isFtlPoint;
	}

	/// <summary>
	/// Returns whether the indicator should be displayed, or null if ShouldShowB() should be called to determine whether the indicator should be displayed.
	/// </summary>
	/// <param name="allowOffScreen">True if the indicator can be shown for off-screen objects.</param>
	/// <param name="isPingable">Whether the indicated object is currently valid to be pinged. A ping will be issued when this changes from false to true.</param>
	public override bool? ShouldShowA(out bool allowOffScreen, out bool isPingable)
	{
		allowOffScreen = false;
		isPingable = false;
		return IsDiscovered;
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
	/// </summary>
	public override void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed)
	{
		if (_customIcons != null)
		{
			normal = _customIcons.Normal;
			highlighted = _customIcons.Highlighted;
			pressed = _customIcons.Pressed;
			return;
		}
		ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
		if (IsFtlPoint)
		{
			SimRoot? sim = Sim;
			if (sim == null || !sim.Nebulas.IsInside(StasisSpawner.Location, (NebulaStrengthInfo nsi) =>
			{
				float? prohibitFtlJumpInThreshold = nsi.TypeRules.ProhibitFtlJumpInThreshold;
				if (prohibitFtlJumpInThreshold.HasValue)
				{
					float valueOrDefault = prohibitFtlJumpInThreshold.GetValueOrDefault();
					return nsi.Strength >= valueOrDefault;
				}
				return false;
			}))
			{
				normal = rules.FtlPointNormalSprite;
				highlighted = rules.FtlPointHighlightedSprite;
				pressed = rules.FtlPointPressedSprite;
				return;
			}
		}
		normal = rules.NeutralShipDotNormalSprite;
		highlighted = rules.NeutralShipDotHighlightedSprite;
		pressed = rules.NeutralShipDotPressedSprite;
	}

	/// <summary>
	/// Can be overridden to render a custom icon. The HasCustomIcon property should also be overridden.
	/// </summary>
	public override void DrawCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale, InputState inputState, bool isOffscreen)
	{
		MissionAssociation association = StasisSpawner.GetMissionAssociation(Game, out Mission _);
		ISprite sprite;
		switch (association)
		{
		default:
			sprite = GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionLandmarkIcon;
			break;
		case MissionAssociation.Tracked:
			sprite = GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionLandmarkIcon;
			break;
		case MissionAssociation.None:
			return;
		}
		ISprite sprite2 = sprite;
		Vector2 offset = ((association == MissionAssociation.Tracked) ? GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionLandmarkIconOffset : GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionLandmarkIconOffset);
		App.Graphics.SetToMaterial(sprite2);
		Rect r = Rect.CenteredOn(uiScreenRect.Center + offset, sprite2.Size);
		Color c = sprite2.VertexColor * colorScale;
		c.A *= Color.A;
		App.Graphics.Draw<Quad>(new Quad(r, c, sprite2.UVRect));
	}

	/// <summary>
	/// Returns the text to display when hovering the mouse cursor over the indicator.
	/// </summary>
	public override string GetMouseoverText()
	{
		Color color = ((!(Game.Gui.GetSelectionState() is LocalFtlJumpState) || !IsValidFtlDestinationForLocalPlayer()) ? TextColor : Game.Gui.Rules.FtlPointColor);
		color *= Sim.Rules.SimGui.ShipTextColorFactor;
		string name = _name?.Text ?? Strings.GetText("Misc/Unknown");
		string text = "<s20>" + color.FormatWithXml(StringTools.EscapeForXml(name)) + "</s20>";
		string prepend = GetNonMouseoverText();
		if (prepend != null)
		{
			text = prepend + "\n" + text;
		}
		StasisSpawner.GetMissionAssociation(Game, out Mission mission);
		if (mission != null)
		{
			text += $"\n<gray>{mission.Name}</gray>";
		}
		return text;
	}

	/// <summary>
	/// Returns the text to display when NOT hovering the mouse cursor over the indicator.
	/// </summary>
	public override string? GetNonMouseoverText()
	{
		if (Game.Gui.GetSelectionState() is LocalFtlJumpState state && IsValidFtlDestinationForLocalPlayer())
		{
			int cost = Sim.GetTotalFtlJumpFuelCost(state.GetJumpingShips(null), WorldLocation, out var canAfford);
			return cost.ToXmlFuelCostString(canAfford);
		}
		return base.GetNonMouseoverText();
	}

	/// <summary>
	/// Will be called when the indicator is left-clicked.
	/// </summary>
	public override void OnClicked()
	{
		Sim.Camera.ViewController.FocusOn(this, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Will be called when the indicator is focused.
	/// </summary>
	public override void OnFocusClicked()
	{
		Sim.Camera.ViewController.FocusOn(this, append: false, playSound: true, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Returns whether this landmark is a point to which the specified player can FTL jump.
	/// </summary>
	public bool IsUsableFtlPointFor(int playerIndex)
	{
		bool b = default;
		int num;
		if (IsFtlPoint && !Sim.Nebulas.IsInside(StasisSpawner.Location, (NebulaStrengthInfo nsi) =>
		{
			float? prohibitFtlJumpInThreshold = nsi.TypeRules.ProhibitFtlJumpInThreshold;
			if (prohibitFtlJumpInThreshold.HasValue)
			{
				float valueOrDefault = prohibitFtlJumpInThreshold.GetValueOrDefault();
				return nsi.Strength >= valueOrDefault;
			}
			return false;
		}))
		{
			bool? flag = Sim.Mode.IsLandmarkOnRadarOfTeam(IsDiscovered, Sim.Mode.GetTeamFromPlayerIndex(playerIndex));
			if (flag.HasValue)
			{
				b = flag == true;
				num = 1;
			}
			else
			{
				num = 0;
			}
		}
		else
		{
			num = 0;
		}
		if (((uint)num & (b ? 1u : 0u)) != 0)
		{
			return !Sim.Mode.AreEnemies(StasisSpawner.ObjectAllegiance, playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Sim == scene;
	}

	/// <summary>
	/// Returns the StasisLandmark attached to the specified StasisSpawner, or null if there is none.
	/// </summary>
	public static StasisLandmark? GetLandmark(StasisSpawner spawner)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		s_spawnerLandmarks.TryGetValue(spawner, out StasisLandmark landmark);
		return landmark;
	}

	/// <summary>
	/// Returns all of the stasis landmarks in the specified SimRoot that optional satisfy the specified condition.
	/// </summary>
	public static IEnumerable<StasisLandmark> GetLandmarks(SimRoot sim, Func<StasisLandmark, bool>? condition = null)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simLandmarks.TryGetValue(sim, out List<StasisLandmark> list))
		{
			if (condition != null)
			{
				return list.Where(condition);
			}
			return list;
		}
		return Enumerable.Empty<StasisLandmark>();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated2()
	{
		s_spawnerLandmarks.Add(StasisSpawner, this);
		List<StasisLandmark> list = s_simLandmarks.GetValue(Sim, (SimRoot _) => new List<StasisLandmark>());
		list.Add(this);
		OnComponentActivated3();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentActivated3()
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated2()
	{
		if (!s_simLandmarks.TryGetValue(Sim, out List<StasisLandmark> landmarks) || !landmarks.Remove(this))
		{
			throw new Exception("StasisLandmark not registered with SimRoot.");
		}
		s_spawnerLandmarks.Remove(StasisSpawner);
		Ship matchingShip = Sim.Ships[StasisSpawner.ReservedObjectID];
		if (matchingShip != null)
		{
			MoveCommand.ReplaceMoveCommandsWith(StasisSpawner.ReservedObjectID, matchingShip);
		}
		OnComponentDeactivated3();
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDeactivated3()
	{
	}

	/// <summary>
	/// Returns whether the ship is a valid FTL local-jump destination.
	/// </summary>
	protected virtual bool IsValidFtlDestinationForLocalPlayer()
	{
		if (IsUsableFtlPointForLocalPlayer)
		{
			return Sim.PlayerInput.SelectedCommandExecutableShips.Any((Ship s) => s.Ftl.HasFtlDrives);
		}
		return false;
	}
}
