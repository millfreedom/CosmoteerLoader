using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Ftl;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special ship component that gets attached to ships that function as globally-visible landmarks.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Landmark")]
internal class Landmark : SpecialShipComponent, ISpecialShipIndicator, ISpecialSightProvider, ISpecialSignificanceProvider
{
	private static readonly ConditionalWeakTable<Ship, Landmark> s_shipLandmarks = new ConditionalWeakTable<Ship, Landmark>();

	private static readonly ConditionalWeakTable<SimRoot, List<Landmark>> s_simLandmarks = new ConditionalWeakTable<SimRoot, List<Landmark>>();

	private Time _updateCooldown;

	/// <summary>
	/// Gets whether this Landmark is a point to which the player can FTL jump.
	/// </summary>
	public virtual bool IsFtlPoint
	{
		get
		{
			if (Ship != null && FtlBeacon.HasOnShip(Ship))
			{
				return !Ship.Nebulas.ProhibitFtlJumpIn;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets the ID of the doodad that spawned this Landmark, or default if it did not spawn from a landmark.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<DoodadRules> DoodadID { get; set; }

	/// <summary>
	/// Gets or sets whether this landmark has been discovered by the player.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsDiscovered
	{
		get;
		set
		{
			if (value != IsDiscovered)
			{
				field = value;
				if (value)
				{
					Discovered?.Invoke(this, EventArgs.Empty);
					Game?.EventHub.OnLandmarkDiscovered(this);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this landmark is currently giving sight for the human players.
	/// </summary>
	public bool GivesSightForHumans { get; private set; }

	/// <summary>
	/// Gets whether the indicator should be visible or not, or null to use the default behavior.
	/// </summary>
	public virtual bool? IsVisible => IsDiscovered || Ship.IsWithinRadarOfLocalPlayer;

	/// <summary>
	/// Gets whether the indicator should be shown when off-screen, or null to use the default behavior.
	/// </summary>
	public virtual bool? AllowOffScreen => Sim.PlayerInput.SelectedCommandExecutableShips.Any((Ship s) => s.Commands.CurDisplayedCommand is BaseFollowCommand baseFollowCommand && baseFollowCommand.Target == Ship) || Sim.Ships.LocalPlayerRadarCirclesIntersectWith(Ship.DetWorldBoundingCircle, deterministic: false);

	/// <summary>
	/// Gets the color to use for the indicator, or null to use the default color.
	/// </summary>
	public virtual Color? IndicatorColor
	{
		get
		{
			if (!IsFtlPoint || !IsDiscovered || Ship.IsEnemiesWithLocalPlayer)
			{
				return null;
			}
			return GameApp.Rules.Game.GameGui.FtlPointColor;
		}
	}

	/// <summary>
	/// Gets the name to use for the indicator, or null to use the default name.
	/// </summary>
	public virtual string? PlainIndicatorName
	{
		get
		{
			if (IsDiscovered)
			{
				if (GameApp.Rules.TryGetDoodadRules(DoodadID, out DoodadRules doodadRules))
				{
					return doodadRules.DescriptionKey?.Text ?? Ship.Metadata.PlainShipName;
				}
				return Ship.Metadata.PlainShipName;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether the default dot icon should be displayed, or null to use the default behavior.
	/// </summary>
	public virtual bool? ShowDefaultIcon => !ShowGhost;

	/// <summary>
	/// Gets whether the ship "ghost" should be displayed instead of the dot, or null to use the default behavior.
	/// </summary>
	public virtual bool? ShowGhost
	{
		get
		{
			if (IsFtlPoint)
			{
				return false;
			}
			if (!IsDiscovered)
			{
				return null;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether the pulse should be displayed around the indicator, or null to use the default behavior.
	/// </summary>
	public virtual bool? ShowPulse
	{
		get
		{
			if (!IsDiscovered)
			{
				return null;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the DrawSpecialIndicator() method should be called.
	/// </summary>
	public virtual bool HasSpecialIndicator => false;

	/// <summary>
	/// Gets whether the ship should be counted when calculating the minimap boundaries, or null to use the default behavior.
	/// </summary>
	public virtual bool? IncludeInMinimapBounds => Sim.Ships.LocalPlayerRadarCirclesIntersectWith(Ship.DetWorldBoundingCircle, deterministic: false);

	/// <summary>
	/// Gets the number used to sort the draw order of this indicator with other indicators.
	/// </summary>
	public virtual int? Sort => 1;

	/// <summary>
	/// Gets the rotation of the indicator's icon.
	/// </summary>
	public virtual Direction IconRotation => Direction.Zero;

	bool? ISpecialSignificanceProvider.IsSignificant => true;

	/// <summary>
	/// Invoked when this landmark is discovered by the player.
	/// </summary>
	public event EventHandler<EventArgs>? Discovered;

	/// <summary>
	/// Creates a new Landmark component.
	/// </summary>
	public Landmark(ID<DoodadRules> doodadID)
	{
		DoodadID = doodadID;
		FixedUpdateBucket = 20;
	}

	/// <summary>
	/// Reads a new Landmark component from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public Landmark(GenericSerialReader reader)
		: base(reader)
	{
		FixedUpdateBucket = 20;
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent to any matching stasis components in the specified collection.
	/// </summary>
	public override void CopyToStasisComponents(IEnumerable<SceneComponent> components)
	{
		base.CopyToStasisComponents(components);
		foreach (StasisLandmark sl in components.OfType<StasisLandmark>())
		{
			sl.IsDiscovered = IsDiscovered;
			if (sl.StasisSpawner is StasisShipSpawner { RememberPhysicalState: not false })
			{
				sl.IsFtlPoint = IsFtlPoint;
			}
		}
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent from any matching stasis components in the specified collection.
	/// </summary>
	public override void CopyFromStasisComponents(IEnumerable<SceneComponent> components)
	{
		base.CopyFromStasisComponents(components);
		foreach (StasisLandmark sl in components.OfType<StasisLandmark>())
		{
			IsDiscovered = sl.IsDiscovered;
		}
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator,
	/// or returns false to use the default icons.
	/// </summary>
	public virtual bool TryGetIcons([MaybeNullWhen(false)] out ISprite normal, [MaybeNullWhen(false)] out ISprite highlighted, [MaybeNullWhen(false)] out ISprite pressed)
	{
		if (IsFtlPoint && IsDiscovered)
		{
			ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
			normal = rules.FtlPointNormalSprite;
			highlighted = rules.FtlPointHighlightedSprite;
			pressed = rules.FtlPointPressedSprite;
			return true;
		}
		normal = null;
		highlighted = null;
		pressed = null;
		return false;
	}

	/// <summary>
	/// Renders any special graphics needed for the indicator.
	/// </summary>
	public virtual void DrawSpecialIndicator(IntRect pixelRect, Rect uiScreenRect, Color colorScale, float fadeAlpha)
	{
	}

	/// <summary>
	/// Returns whether the ship is within sight of the specified team, or null to use the default behavior.
	/// </summary>
	public virtual bool? IsWithinSightOf(int team)
	{
		return null;
	}

	/// <summary>
	/// Gets whether this indicator is a point to which a player can ftl jump to
	/// </summary>
	public bool IsUsableFtlPointFor(int playerIndex)
	{
		if (IsFtlPoint && IsWithinRadarOf(Sim.Mode.GetTeamFromPlayerIndex(playerIndex)) == true)
		{
			return !Sim.Mode.AreEnemies(Ship.Metadata.PlayerIndex, playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the ship is within radar range of the specified team, or null to use the default behavior.
	/// </summary>
	public virtual bool? IsWithinRadarOf(int team)
	{
		return Sim.Mode.IsLandmarkOnRadarOfTeam(IsDiscovered, team);
	}

	/// <summary>
	/// Returns whether the ship gives sight for the specified team, or null to use the default behavior.
	/// </summary>
	public virtual bool? GivesSightFor(int team)
	{
		if (team == 0 && GivesSightForHumans)
		{
			return true;
		}
		return null;
	}

	/// <summary>
	/// Returns whether the interior of the ship should be shown for the local player, or null to use the default behavior.
	/// </summary>
	public virtual bool? ShowInterior()
	{
		return null;
	}

	/// <summary>
	/// Returns the Landmark component attached to the specified ship, or null if there is none.
	/// </summary>
	public static Landmark? GetLandmark(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		s_shipLandmarks.TryGetValue(ship, out Landmark landmark);
		return landmark;
	}

	/// <summary>
	/// Returns all of the landmarks in the specified SimRoot that optional satisfy the specified condition.
	/// </summary>
	public static IEnumerable<Landmark> GetLandmarks(SimRoot sim, Func<Landmark, bool>? condition = null)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simLandmarks.TryGetValue(sim, out List<Landmark> list))
		{
			if (condition != null)
			{
				return list.Where(condition);
			}
			return list;
		}
		return Enumerable.Empty<Landmark>();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		s_shipLandmarks.Add(Ship, this);
		List<Landmark> list = s_simLandmarks.GetValue(Sim, (SimRoot _) => new List<Landmark>());
		list.Add(this);
		Ship.Metadata.PlayerIndexChanged += OnPlayerIndexChanged;
		Ship.SpecialShipIndicator = this;
		Ship.SpecialSightProvider = this;
		Ship.SpecialSignificanceProvider = this;
		OnComponentActivated2();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentActivated2()
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated()
	{
		if (!s_simLandmarks.TryGetValue(Sim, out List<Landmark> landmarks) || !landmarks.Remove(this))
		{
			throw new Exception("Landmark not registered with SimRoot.");
		}
		s_shipLandmarks.Remove(Ship);
		Ship.Metadata.PlayerIndexChanged -= OnPlayerIndexChanged;
		Ship.SpecialShipIndicator = null;
		Ship.SpecialSightProvider = null;
		Ship.SpecialSignificanceProvider = null;
		OnComponentDeactivated2();
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDeactivated2()
	{
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_updateCooldown -= fixedUpdater.Interval;
		if (_updateCooldown <= Time.Zero)
		{
			if (Ship.IsWithinSightOfLocalPlayer)
			{
				IsDiscovered = true;
			}
			if (IsDiscovered && !Ship.IsEnemiesWith(0) && Sim.Ships.DetHasIntersectingWith(Ship.Sensors.DetWorldSightCircle, approximate: false, false, (Ship s) => s != Ship && s.Metadata.Team == 0))
			{
				GivesSightForHumans = true;
			}
			else
			{
				GivesSightForHumans = false;
			}
			_updateCooldown += (Time)1.0;
		}
	}

	/// <summary>
	/// Called when the ship's player index has been changed.
	/// </summary>
	private void OnPlayerIndexChanged(object? sender, EventArgs e)
	{
		if (Ship.Metadata.PlayerIndex == -3)
		{
			OnJunked(Ship);
		}
	}

	/// <summary>
	/// Called when this landmark has become junk.
	/// </summary>
	protected virtual void OnJunked(Ship ship)
	{
		ship.RemoveSpecialComponent(this);
	}
}
