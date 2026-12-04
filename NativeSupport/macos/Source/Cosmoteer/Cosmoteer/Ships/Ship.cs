using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.TechTree;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Resources;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Ftl;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Parts.Sensors;
using Cosmoteer.Ships.Parts.Thrusters;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Repairs.Graphics;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Special;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectBits;
using Halfling.Timing;

namespace Cosmoteer.Ships;

/// <summary>
/// Encapsulates a single ship in the scene and all the components and objects contained therein.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class Ship : SimObject, IGenericSerializable, ITarget, IFocusTarget, IFrameOfReference, IFrameOfRotation, IDeletableSimObject, ITransformableSimObject, ISelectableSimObject
{
	private static readonly char[] SAVE_FILE_HEADER = new char[9] { 'C', 'O', 'S', 'M', 'O', 'S', 'H', 'I', 'P' };

	private static readonly ConditionalWeakTable<Ship, HashSet<string>> s_labels = new ConditionalWeakTable<Ship, HashSet<string>>();

	private readonly List<SpecialShipComponent> _specialComponents = new List<SpecialShipComponent>();

	private bool? _inSightOfLocalPlayer;

	private bool? _constructionEqualsRebuild;

	private bool _constructionEqualsRebuildHandlersRegistered;

	private bool _needsBlueprintValidityCheck;

	private ConstructionManager? p_constructionManager;

	private BlueprintRenderer? p_blueprintRenderer;

	private RedprintRenderer? p_redprintRenderer;

	/// <summary>
	/// Gets whether this ship has been disposed.
	/// </summary>
	public bool IsDisposed { get; private set; }

	/// <summary>
	/// Gets the global ship rules.
	/// </summary>
	public ShipRules Rules { get; }

	/// <summary>
	/// Gets the ship's metadata.
	/// </summary>
	public ShipMetadata Metadata { get; }

	/// <summary>
	/// Gets the role manager component.
	/// </summary>
	public RoleManager Roles { get; }

	/// <summary>
	/// Gets the parts manager component.
	/// </summary>
	public PartsManager Parts { get; }

	/// <summary>
	/// Gets the doors manager component.
	/// </summary>
	public DoorsManager Doors { get; }

	/// <summary>
	/// Gets whether this Ship is a point to which the player can *currently* jump, which is only true if it is discovered.
	/// </summary>
	public bool IsUsableFtlPointForLocalPlayer => IsUsableFtlPointFor(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the construction manager component.
	/// </summary>
	public ConstructionManager ConstructionManager
	{
		get
		{
			if (p_constructionManager == null)
			{
				p_constructionManager = new ConstructionManager(this);
				Components.Add(p_constructionManager);
				Parts.OnConstructionManagerCreated(p_constructionManager);
				BlueprintParts.OnConstructionManagerCreated(p_constructionManager);
				OptionalRedprintRenderer?.OnConstructionManagerCreated(p_constructionManager);
				Doors.OnConstructionManagerCreated(p_constructionManager);
				BlueprintDoors.OnConstructionManagerCreated(p_constructionManager);
				Jobs.OnConstructionManagerCreated(p_constructionManager);
				if (_constructionEqualsRebuildHandlersRegistered)
				{
					p_constructionManager.PartConstructionQueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.PartConstructionUnqueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.PartDeconstructionQueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.PartDeconstructionUnqueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.DoorConstructionQueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.DoorConstructionUnqueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.DoorDeconstructionQueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
					p_constructionManager.DoorDeconstructionUnqueued += delegate
					{
						_constructionEqualsRebuild = null;
					};
				}
				ConstructionManagerCreated?.Invoke(this, EventArgs.Empty);
			}
			return p_constructionManager;
		}
	}

	/// <summary>
	/// Gets the construction manager component but only if one has been created.
	/// </summary>
	public ConstructionManager? OptionalConstructionManager => p_constructionManager;

	/// <summary>
	/// Gets the structure contiguity manager component.
	/// </summary>
	public StructureContiguityManager StructureContiguity { get; }

	/// <summary>
	/// Gets the path contiguity manager component.
	/// </summary>
	public PathContiguityManager PathContiguity { get; }

	/// <summary>
	/// Gets the thruster manager component.
	/// </summary>
	public ThrusterManager Thrusters { get; }

	/// <summary>
	/// Gets the FTL manager component.
	/// </summary>
	public FtlManager Ftl { get; }

	/// <summary>
	/// Gets the weapon manager component.
	/// </summary>
	public WeaponManager Weapons { get; }

	/// <summary>
	/// Gets the sensor manager component.
	/// </summary>
	public SensorManager Sensors { get; }

	/// <summary>
	/// Gets the crew manager component.
	/// </summary>
	public ShipCrewManager Crew { get; }

	/// <summary>
	/// Gets the resource manager component.
	/// </summary>
	public ResourceManager Resources { get; }

	public ResourceStorageManager ResourceStorages { get; }

	/// <summary>
	/// Gets the ship renderer component.
	/// </summary>
	public ShipRenderer Renderer { get; }

	/// <summary>
	/// Gets the ship physics component.
	/// </summary>
	public ShipPhysics Physics { get; }

	/// <summary>
	/// Gets the ship status manager component.
	/// </summary>
	public ShipStatusManager Statuses { get; }

	/// <summary>
	/// Gets the ship part network manager component.
	/// </summary>
	public ShipPartNetworkManager<Part, PartComponent, IRoutedPartNetworkPort<Part, PartComponent>> PartNetworks { get; }

	/// <summary>
	/// Gets the ship blueprint part network manager component.
	/// </summary>
	public ShipPartNetworkManager<BlueprintPart, BlueprintPartComponent, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>> BlueprintPartNetworks { get; }

	/// <summary>
	/// Gets the ship destroyed part port handler.
	/// </summary>
	public SimplePortHandler<BaseDestroyedPartNetworkPort> DestroyedPorts { get; } = new SimplePortHandler<BaseDestroyedPartNetworkPort>();

	/// <summary>
	/// Gets the command manager component.
	/// </summary>
	public CommandManager Commands { get; }

	/// <summary>
	/// Gets the path manager component.
	/// </summary>
	public PathManager Paths { get; }

	/// <summary>
	/// Gets the job manager component.
	/// </summary>
	public JobManager Jobs { get; }

	/// <summary>
	/// Gets the blueprint parts manager component.
	/// </summary>
	public BlueprintPartsManager BlueprintParts { get; }

	/// <summary>
	/// Gets the blueprint doors manager component.
	/// </summary>
	public BlueprintDoorsManager BlueprintDoors { get; }

	/// <summary>
	/// Gets the blueprint structure contiguity manager component.
	/// </summary>
	public BlueprintContiguityManager BlueprintContiguity { get; }

	/// <summary>
	/// Gets the blueprint renderer component.
	/// </summary>
	public BlueprintRenderer BlueprintRenderer => p_blueprintRenderer ?? (p_blueprintRenderer = new BlueprintRenderer(this));

	/// <summary>
	/// Gets the blueprint renderer component, but only if it has already been created.
	/// </summary>
	public BlueprintRenderer? OptionalBlueprintRenderer => p_blueprintRenderer;

	/// <summary>
	/// Gets the build history for this ship.
	/// </summary>
	public ShipHistoryManager BuildHistory { get; }

	/// <summary>
	/// Gets the paint history for this ship.
	/// </summary>
	public PaintHistoryManager PaintHistory { get; }

	/// <summary>
	/// Gets the role history for this ship.
	/// </summary>
	public RoleHistoryManager RoleHistory { get; }

	/// <summary>
	/// Gets the resources history for this ship.
	/// </summary>
	public ResourcesHistoryManager ResourcesHistory { get; }

	/// <summary>
	/// Gets the destroyed parts manager for this ship.
	/// </summary>
	public DestroyedPartsManager DestroyedParts { get; }

	/// <summary>
	/// Gets the destroyed doors manager for this ship.
	/// </summary>
	public DestroyedDoorsManager DestroyedDoors { get; }

	/// <summary>
	/// Gets the redprint renderer component.
	/// </summary>
	public RedprintRenderer RedprintRenderer
	{
		get
		{
			if (p_redprintRenderer == null)
			{
				p_redprintRenderer = new RedprintRenderer(this);
				ConstructionManager cm = OptionalConstructionManager;
				if (cm != null)
				{
					p_redprintRenderer.OnConstructionManagerCreated(cm);
				}
			}
			return p_redprintRenderer;
		}
	}

	/// <summary>
	/// Gets the redprint renderer component but doesn't create it if it doesn't already exist.
	/// </summary>
	public RedprintRenderer? OptionalRedprintRenderer => p_redprintRenderer;

	/// <summary>
	/// Gets the DecalsManager for each decal layer.
	/// </summary>
	public DecalsManager[] DecalLayers { get; } = new DecalsManager[GameApp.Rules.DecalLayers];

	/// <summary>
	/// Gets the object that tracks the nebulas for this ship.
	/// </summary>
	public ShipNebulasTracker Nebulas { get; private set; }

	/// <summary>
	/// Gets the ShipIndicatorSource for this ship.
	/// </summary>
	public ShipIndicatorSource IndicatorSource { get; }

	/// <summary>
	/// Gets the random number generator for this ship.
	/// </summary>
	public FastRand Rand { get; }

	/// <summary>
	/// Gets the ShipScriptAccess object for this ship.
	/// </summary>
	public ShipScriptAccess ScriptAccess => field ?? (field = new ShipScriptAccess(this));

	/// <summary>
	/// Gets or sets the component that manages this ship's individual AI.
	/// </summary>
	public ShipAI? AI
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null)
				{
					field.Node = null;
				}
				field = value;
				if (field != null)
				{
					field.Node = this;
				}
			}
		}
	}

	/// <summary>
	/// Gets the list of all SpecialShipComponents currently attached to this ship.
	/// </summary>
	public IReadOnlyList<SpecialShipComponent> SpecialComponents => _specialComponents;

	/// <summary>
	/// Gets or sets the special command context to use for this ship.
	/// </summary>
	public ISpecialCommandContext? SpecialCommandContext { get; set; }

	/// <summary>
	/// Gets or sets the special ship indicator to use for this ship.
	/// </summary>
	public ISpecialShipIndicator? SpecialShipIndicator
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				IndicatorSource.RefreshActive();
			}
		}
	}

	/// <summary>
	/// Gets or sets the special sight provider to use for this ship.
	/// </summary>
	public ISpecialSightProvider? SpecialSightProvider { get; set; }

	/// <summary>
	/// Gets or sets the special stasis handler to use for this ship.
	/// </summary>
	public ISpecialStasisHandler? SpecialStasisHandler { get; set; }

	/// <summary>
	/// Gets or sets the special significance provider to use for this ship.
	/// </summary>
	public ISpecialSignificanceProvider? SpecialSignificanceProvider { get; set; }

	/// <summary>
	/// Returns whether this ship is significant for the purposes of displaying it in the UI
	/// and other major player interactions. This is controlled by the game mode manager, but
	/// if there is no game mode manager, then this will be true if it has all parts required for operational command.
	/// </summary>
	public bool IsSignificant { get; private set; }

	/// <summary>
	/// Gets whether this ship is owned by the local player.
	/// </summary>
	public bool IsLocalPlayerShip => Commands.IsCommandableByLocalPlayer;

	/// <summary>
	/// Gets whether this ship is owned by one of the human players in the game.
	/// </summary>
	public bool IsHumanPlayerShip => Sim?.Mode.IsHumanPlayerShip(this) ?? false;

	/// <summary>
	/// Gets whether this ship's interior, stats, and other non-public characteristics can be viewed by the local player.
	/// </summary>
	public bool IsViewableByLocalPlayer
	{
		get
		{
			if (IsLocalPlayerShip)
			{
				return true;
			}
			if (Game != null)
			{
				if (Game.LocalPlayerState.Team == -5)
				{
					return true;
				}
				if (Sim.Mode.AreAllies(Metadata.PlayerIndex, Game.LocalPlayerIndex))
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is within sight of any local player ship.
	/// </summary>
	public bool IsWithinSightOfLocalPlayer
	{
		get
		{
			bool? inSightOfLocalPlayer = _inSightOfLocalPlayer;
			if (!inSightOfLocalPlayer.HasValue)
			{
				bool? flag = (_inSightOfLocalPlayer = Game == null || IsWithinSightOfTeam(Game.LocalPlayerState.Team));
				return flag.Value;
			}
			return inSightOfLocalPlayer == true;
		}
	}

	/// <summary>
	/// Gets whether this ship is within radar range of any local player ship.
	/// </summary>
	public bool IsWithinRadarOfLocalPlayer => IsWithinRadarOfTeam(Game.LocalPlayerState.Team);

	/// <summary>
	/// Gets whether this ship is enemies with the local player.
	/// </summary>
	public bool IsEnemiesWithLocalPlayer => IsEnemiesWith(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets whether this ship is allies with the local player.
	/// </summary>
	public bool IsAlliesWithLocalPlayer => IsAlliesWith(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets whether this ship should be considered "junk".
	/// </summary>
	public bool IsJunk
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Metadata.PlayerIndex == -3;
		}
	}

	/// <summary>
	/// Returns whether right-clicking this ship should default to attacking it.
	/// </summary>
	public bool DefaultToAttack
	{
		get
		{
			if (!Sim.PlayerInput.SelectedShips.Any(DefaultToAttackFrom))
			{
				return Sim.PlayerInput.HasSelectedWeapons((Weapon w) => w.Rules.CanBeGivenExplicitTarget && w.Ship != null && DefaultToAttackFrom(w.Ship));
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ship can be attacked by the local player's ships.
	/// </summary>
	public bool CanBeAttackedByLocalPlayer => CanBeAttackedBy(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets whether it is currently legal to construct/repair this ship.
	/// </summary>
	public bool IsConstructionLegal
	{
		get
		{
			if (Sim != null)
			{
				return Sim.Mode.GetConstructionLegality(this) == ConstructionLegality.Legal;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is currently selected by the player.
	/// </summary>
	public bool IsSelected
	{
		get
		{
			if (Sim != null)
			{
				return Sim.PlayerInput.IsShipSelected(this);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is currently selected by the creative mode object selection tool.
	/// </summary>
	public bool IsSelectedBySelectTool
	{
		get
		{
			if (!(Game?.Mode is CreativeGameModeManager mode))
			{
				return false;
			}
			return mode.SelectObjectsState.IsObjectSelected(this);
		}
	}

	/// <summary>
	/// Gets whether this ship can be selected by the local player.
	/// </summary>
	public bool IsSelectable
	{
		get
		{
			if (IsWithinSightOfLocalPlayer)
			{
				if (!Settings.AllowShipDeselection && !IsLocalPlayerShip)
				{
					return !Sim.PlayerInput.SelectedShips.Any((Ship s) => s.IsLocalPlayerShip);
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is currently on-screen in the main view (not the miniview).
	/// </summary>
	public bool IsOnScreen
	{
		get
		{
			if (Sim != null)
			{
				return Sim.WorldViewRect.IntersectsWith(WorldBoundingCircle);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the center of this ship is currently on-screen in the main view (not the miniview).
	/// </summary>
	public bool IsCenterOnScreen
	{
		get
		{
			if (Sim != null)
			{
				return Sim.WorldViewRect.Contains(WorldCenter);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is entirely on-screen in the main view (not the miniview).
	/// </summary>
	public bool IsEntirelyOnScreen => Sim.WorldViewRect.Contains(WorldBoundingCircle);

	/// <summary>
	/// Returns whether this ship is either on-screen in the main view (not the miniview) or near to it.
	/// </summary>
	public bool IsNearOnScreen
	{
		get
		{
			if (Sim == null)
			{
				return false;
			}
			RotRect worldViewRect = Sim.WorldViewRect;
			return worldViewRect.Inflate(worldViewRect.Size).IntersectsWith(WorldBoundingCircle);
		}
	}

	/// <summary>
	/// Gets whether this ship is within view of the player for the purposes of determining whether media effects should play.
	/// </summary>
	public bool IsInView
	{
		get
		{
			if (IsWithinSightOfLocalPlayer)
			{
				if (!IsNearOnScreen)
				{
					return Game?.Gui.Miniview.TrackedShip == this;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the ship-relative direction that is considered to be this ship's "forward" direction.
	/// </summary>
	public Direction FlightDirection => Metadata.FlightDirection.Confirmed.ToDirection();

	/// <summary>
	/// Gets the world-relative direction that is considered to be this ship's "forward" direction.
	/// </summary>
	public Direction WorldFlightDirection => Rotation + (float)FlightDirection;

	/// <summary>
	/// Gets the deterministic world-relative direction that is considered to be this ship's "forward" direction.
	/// </summary>
	public Direction DetWorldFlightDirection => DetRotation + (float)FlightDirection;

	/// <summary>
	/// Returns the current deterministic location of this ship.
	/// This is the same as its physics body's location.
	/// </summary>
	public Halfling.Geometry.Vector2 DetLocation => Physics.PhysicsWrapper.Location;

	/// <summary>
	/// Gets the current deterministic world-relative rotation of this ship.
	/// </summary>
	public Direction DetRotation => Physics.PhysicsWrapper.Rotation;

	/// <summary>
	/// Gets the amount by which the deterministic location of this ship is ahead of its interpolated location.
	/// </summary>
	public Halfling.Geometry.Vector2 DetLocationOffset => DetLocation - Location;

	/// <summary>
	/// Gets the amount by which the deterministic rotation of this is ahead of its interpolated rotation.
	/// </summary>
	public Angle DetRotationOffset => DetRotation - (float)Rotation;

	/// <summary>
	/// Gets or sets the world-relative center of the ship.
	/// </summary>
	public Halfling.Geometry.Vector2 WorldCenter
	{
		get
		{
			return Parts.WorldCenter;
		}
		set
		{
			SetTransform(value - (Parts.LocalCenter * Scale).RotateAroundOrigin(DetRotation), DetRotation);
		}
	}

	/// <summary>
	/// Gets the ship-relative center of the ship.
	/// </summary>
	public Halfling.Geometry.Vector2 LocalCenter => Parts.LocalCenter;

	/// <summary>
	/// Gets the current deterministic world-relative center of this ship.
	/// </summary>
	public Halfling.Geometry.Vector2 DetWorldCenter => Parts.DetWorldCenter;

	/// <summary>
	/// Gets the world-relative bounding circle around the entire ship.
	/// </summary>
	public Circle WorldBoundingCircle => Parts.WorldBoundingCircle;

	/// <summary>
	/// Gets the deterministic world-relative bounding circle around all of the parts in this ship.
	/// </summary>
	public Circle DetWorldBoundingCircle => Parts.DetWorldBoundingCircle;

	/// <summary>
	/// Gets the ship-relative bounding radius of this ship, or 0 if it has no parts.
	/// </summary>
	public float BoundingRadius => Parts.BoundingRadius;

	/// <summary>
	/// Gets the world-relative bounding radius of this ship, or 0 if it has no parts.
	/// This is deterministic because a ship's scale is constant.
	/// </summary>
	public float WorldBoundingRadius => Parts.WorldBoundingRadius;

	/// <summary>
	/// Gets the total value of the entire ship in its current physical state (minus any cost to repair), excluding crew and resources.
	/// </summary>
	public int BasePhysicalValue => Parts.TotalMoneyValue - Parts.RepairableParts.GetTotalCostToRepairDamagedParts() + Doors.TotalMoneyValue;

	/// <summary>
	/// Gets the total value of the entire ship in its current physical state (minus any cost to repair), including crew and resources.
	/// </summary>
	public int TotalPhysicalValue => BasePhysicalValue + Crew.TotalMoneyValue + Resources.TotalMoneyValue;

	/// <summary>
	/// Gets the total value of this ship for the purposes of calculating the player's difficulty tier, which is the total value of the ship and its crew but not its resources.
	/// </summary>
	public int DifficultyValue => BasePhysicalValue + Crew.TotalMoneyValue;

	/// <summary>
	/// Gets the total cost to construct an identical ship from its blueprints, excluding crew and resources.
	/// </summary>
	public int BaseBlueprintCost => BlueprintParts.TotalMoneyValue + BlueprintDoors.TotalMoneyValue;

	/// <summary>
	/// Gets whether the ship's physical parts and doors currently matches its blueprints.
	/// </summary>
	public bool PhysicalMatchesBlueprints
	{
		get
		{
			if (Parts.MatchesBlueprints)
			{
				return Doors.MatchesBlueprints;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the ship's blueprints are currently valid.
	/// </summary>
	public bool AreBlueprintsValid
	{
		get
		{
			if (BlueprintParts.IsValid)
			{
				return BlueprintDoors.IsValid;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the ship's blueprints can currently be saved.
	/// </summary>
	public bool CanSaveBlueprints
	{
		get
		{
			if (BlueprintParts.Count > 0)
			{
				return AreBlueprintsValid;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship needs any repairs, excluding killed crew.
	/// </summary>
	public bool NeedsPhysicalRepairs
	{
		get
		{
			if (Parts.RepairableParts.DamagedRepairableParts.Count <= 0 && Parts.RepairableParts.SoftRepairableParts.Count <= 0)
			{
				return NeedsRebuild;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ship currently needs any repairs, including killed crew.
	/// </summary>
	public bool NeedsRepairs
	{
		get
		{
			if (!NeedsPhysicalRepairs)
			{
				if (Crew.KilledCrew > 0 && Crew.Assigned.Count < Crew.TotalCrewCapacity + DestroyedParts.TotalCrewCapacity)
				{
					return Sim.Mode.RepairHiresCrew(this);
				}
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ship currently has any destroyed parts or doors that need rebuilding.
	/// </summary>
	public bool NeedsRebuild
	{
		get
		{
			if (DestroyedParts.Count <= 0)
			{
				return DestroyedDoors.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets or sets whether this ship is currently invulnerable to enemy fire.
	/// </summary>
	public bool SelfInvulnerable { get; set; }

	/// <summary>
	/// Gets whether this ship is currently invulnerable to enemy fire, which can be true if SelfInvulnerable is true or
	/// </summary>
	public bool IsInvulnerable
	{
		get
		{
			if (!SelfInvulnerable)
			{
				return Sim.Mode.IsInvulnerable(this);
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ship is currently self-destructing.
	/// </summary>
	public bool IsSelfDestructing { get; private set; }

	/// <summary>
	/// Gets whether this ship should be shown in the minimap.
	/// </summary>
	public bool ShowOnMinimap
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (SpecialShipIndicator?.IsVisible ?? IsSignificant)
			{
				if (!IsLocalPlayerShip)
				{
					return IsWithinRadarOfLocalPlayer;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets the tags for other spawners to use.
	/// </summary>
	public HashSet<ID<SimObjectSpawner>>? Tags { get; set; }

	/// <summary>
	/// Gets whether this ship is inside a nebula that hides it to outside observers not within the same index.
	/// </summary>
	public int? IsHiddenToSight
	{
		get
		{
			if (!Rules.AlwaysVisibleInNebulas)
			{
				int? hidesToOutsideObservers = Nebulas.HidesToOutsideObservers;
				if (hidesToOutsideObservers.HasValue)
				{
					int index = hidesToOutsideObservers.GetValueOrDefault();
					if (!IsTemporarilyRevealed)
					{
						return index;
					}
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether this ship can see other ships that are hidden in nebulas of the same index.
	/// </summary>
	public int? SightRevealsHidden => Nebulas.HidesToOutsideObservers;

	/// <summary>
	/// Gets whether this ship is inside a nebula that hides its radar signature to outside observers.
	/// </summary>
	public int? IsHiddenToRadar
	{
		get
		{
			int? hidesRadarToOutsideObservers = Nebulas.HidesRadarToOutsideObservers;
			if (hidesRadarToOutsideObservers.HasValue)
			{
				int index = hidesRadarToOutsideObservers.GetValueOrDefault();
				if (!IsTemporarilyRevealed)
				{
					return index;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether this ship's radar can detect other ships that are hidden in nebulas of the same index.
	/// </summary>
	public int? RadarRevealsHidden => Nebulas.HidesRadarToOutsideObservers;

	/// <summary>
	/// Gets whether this ship has been temporarily revealed because it has fired its weapons recently.
	/// </summary>
	public bool IsTemporarilyRevealed => Sim.LogicalTime < Weapons.LastWeaponFireTime + Rules.WeaponFireRevealDuration;

	/// <summary>
	/// Gets whether crew should be allowed to automatically exit the ship without explicit instruction from the player.
	/// </summary>
	public bool AllowAutoCrewExit => Physics.Body?.LinearVelocity.LengthSquared() <= Rules.MaxCrewExitShipSpeed.Squared();

	Direction ITarget.DetWorldRotation => DetRotation;

	Halfling.Geometry.Vector2 ITarget.WorldVelocity => Physics.Body.LinearVelocity;

	Angle ITarget.AngularVelocity => Physics.Body.AngularVelocity;

	Halfling.Geometry.Vector2 ITarget.WorldAcceleration => Thrusters.WorldLinearAcceleration;

	Angle ITarget.AngularAcceleration => Thrusters.AngularAcceleration;

	Halfling.Geometry.Vector2 ITarget.WorldCenterOfMass => Physics.Body.WorldCenter;

	ILinearDragSolver? ITarget.LinearDragSolver
	{
		get
		{
			if (!Thrusters.HasZeroThrust)
			{
				return null;
			}
			return Physics.Body?.LinearDragSolver;
		}
	}

	IAngularDragSolver? ITarget.AngularDragSolver
	{
		get
		{
			if (!Thrusters.HasZeroThrust)
			{
				return null;
			}
			return Physics.Body?.AngularDragSolver;
		}
	}

	Ship ITarget.Ship => this;

	Halfling.Geometry.Vector2 IFocusTarget.WorldCenter
	{
		get
		{
			if (Game == null || !Game.Gui.ShipGui.BuildToolbox.SelfActive || !Game.Gui.ShipGui.BuildToolbox.IsEditingBlueprints)
			{
				return WorldCenter;
			}
			return BlueprintParts.WorldCenter;
		}
	}

	Halfling.Geometry.Vector2 IFocusTarget.WorldVelocity => Physics.Body?.LinearVelocity ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);

	/// <summary>
	/// Gets whether the player can zoom in-and-out relative to the mouse cursor when this frame of reference is active.
	/// </summary>
	bool IFrameOfReference.AllowZoomAtCursor => false;

	/// <summary>
	/// Gets the frame of reference to use for the selection rect.
	/// </summary>
	IFrameOfReference IFrameOfReference.SelectionRectFrameOfReference => this;

	Direction IFrameOfRotation.FRZeroRotation => FlightDirection + Angle.Ninety;

	RotRect ISelectableSimObject.SelectionRect => TransformShapeToWorld((RotRect)Parts.BoundingRect.GetValueOrDefault()).Inflate(1f, 1f);

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.WorldScale => WorldUniformScale;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool ITransformableSimObject.CanScale => false;

	/// <summary>
	/// Invoked after all core ship components have been created.
	/// </summary>
	public event EventHandler<EventArgs>? ComponentsCreated;

	/// <summary>
	/// Invoked right before this ship makes an FTL jump.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeFtlJump;

	/// <summary>
	/// Invoked after this ship creates its construction manager.
	/// </summary>
	public event EventHandler<EventArgs>? ConstructionManagerCreated;

	event EventHandler<EventArgs> IFrameOfRotation.WorldRotationChanged
	{
		add
		{
			WorldTransformChanged += value;
		}
		remove
		{
			WorldTransformChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new ship with no parts.
	/// </summary>
	private Ship(ShipRules rules, string shipName, int playerIndex, ulong? randSeed, bool createDefaultRole, ObjectID id = default(ObjectID))
		: base(id, "Ship: " + shipName)
	{
		Rules = rules;
		Name = "Ship: " + shipName;
		UniformScale = rules.ShipScale;
		Metadata = new ShipMetadata(this, shipName, playerIndex);
		Roles = new RoleManager(this, createDefaultRole);
		Parts = new PartsManager(this);
		Doors = new DoorsManager(this);
		StructureContiguity = new StructureContiguityManager(this);
		PathContiguity = new PathContiguityManager(this);
		Ftl = new FtlManager(this);
		Weapons = new WeaponManager(this);
		Sensors = new SensorManager(this);
		Crew = new ShipCrewManager(this);
		Resources = new ResourceManager(this);
		ResourceStorages = new ResourceStorageManager(this);
		Renderer = new ShipRenderer(this);
		Physics = new ShipPhysics(this);
		Statuses = new ShipStatusManager(this);
		PartNetworks = new ShipPartNetworkManager<Part, PartComponent, IRoutedPartNetworkPort<Part, PartComponent>>(this, Parts);
		Commands = new CommandManager(this);
		Thrusters = new ThrusterManager(this);
		Paths = new PathManager(this);
		Jobs = new JobManager(this);
		BlueprintParts = new BlueprintPartsManager(this);
		BlueprintDoors = new BlueprintDoorsManager(this);
		BlueprintContiguity = new BlueprintContiguityManager(this);
		BlueprintPartNetworks = new ShipPartNetworkManager<BlueprintPart, BlueprintPartComponent, IRoutedPartNetworkPort<BlueprintPart, BlueprintPartComponent>>(this, BlueprintParts);
		DestroyedParts = new DestroyedPartsManager(this);
		DestroyedDoors = new DestroyedDoorsManager(this);
		for (int layer = 0; layer < DecalLayers.Length; layer++)
		{
			DecalLayers[layer] = new DecalsManager(this, Renderer.GetDecalLayerQuads(layer));
		}
		IndicatorSource = new ShipIndicatorSource(this);
		BuildHistory = new ShipHistoryManager(this, UpdateShipFlags.Build | UpdateShipFlags.DestroyBlocking);
		PaintHistory = new PaintHistoryManager(this);
		RoleHistory = new RoleHistoryManager(this);
		ResourcesHistory = new ResourcesHistoryManager(this);
		Nebulas = new ShipNebulasTracker(this);
		Rand = new FastRand(randSeed ?? App.Rand.UInt64());
		ComponentsCreated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Creates a new ship with no parts.
	/// </summary>
	public Ship(ShipRules rules, string shipName, int playerIndex, ulong? randSeed = null, ObjectID id = default(ObjectID))
		: this(rules, shipName, playerIndex, randSeed, createDefaultRole: true, id)
	{
	}

	/// <summary>
	/// Creates a new ship initialized from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private Ship(GenericSerialReader reader)
		: this(LoadRules(reader), "", 0, 0uL, reader.ReadOptionalFromPath<ObjectID>("UniqueID", default))
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		ss.SetCustomObject(this);
		if (reader.TryGetReaderForPath("Roles", out GenericSerialReader rolesReader))
		{
			Roles.ReadFrom(rolesReader);
		}
		if (Roles.Count == 0)
		{
			Roles.AddDefaultExistingShipRole();
		}
		Metadata.ReadFrom(reader.GetReaderForPath("Metadata"));
		if (reader.TryGetReaderForPath("Weapons", out GenericSerialReader weaponsReader))
		{
			Weapons.ReadFrom(weaponsReader);
		}
		Parts.ReadFrom(reader.GetReaderForPath("Parts"));
		Doors.ReadFrom(reader.GetReaderForPath("Doors"));
		Crew.ReadFrom(reader.GetReaderForPath("Crew"));
		if (reader.TryGetReaderForPath("Resources", out GenericSerialReader resourcesReader))
		{
			Resources.ReadFrom(resourcesReader);
		}
		reader.TryReadContentFromPath("ResourceStorages", ResourceStorages);
		Jobs.ReadFrom(reader.GetReaderForPath("Jobs"));
		Physics.ReadFrom(reader.GetReaderForPath("Physics"));
		Commands.ReadFrom(reader.GetReaderForPath("Commands"));
		BlueprintParts.ReadFrom(reader.GetReaderForPath("BlueprintParts"));
		BlueprintDoors.ReadFrom(reader.GetReaderForPath("BlueprintDoors"));
		if (reader.TryGetReaderForPath("DestroyedParts", out GenericSerialReader destroyedPartsReader))
		{
			DestroyedParts.ReadFrom(destroyedPartsReader);
		}
		foreach (Part part in Parts)
		{
			if ((part.Flags & PartFlags.SpawnedFromDestroyed) != 0 && !part.IsUnderlyingOfDestroyed)
			{
				Parts.ClearSpawnedFromDestroyed(part);
			}
		}
		if (reader.TryGetReaderForPath("DestroyedDoors", out GenericSerialReader destroyedDoorsReader))
		{
			DestroyedDoors.ReadFrom(destroyedDoorsReader);
		}
		if (reader.TryGetReaderForPath("ConstructionManager", out GenericSerialReader cmReader))
		{
			ConstructionManager.ReadFrom(cmReader);
		}
		for (int layer = 0; layer < DecalLayers.Length; layer++)
		{
			string name = $"Decals{layer + 1}";
			if (reader.TryGetReaderForPath(name, out GenericSerialReader layerReader))
			{
				DecalLayers[layer].ReadFrom(layerReader);
			}
		}
		reader.TryReadContentFromPath("Statuses", Statuses);
		reader.TryReadContentFromPath("Rand", Rand);
		ID<ShipAIRules>? aiRulesID = reader.ReadOptionalFromPath<ID<ShipAIRules>?>("AIType", null);
		if (aiRulesID.HasValue && aiRulesID.ToString() != "")
		{
			ShipAIRules aiRules = GameApp.Rules.ShipAIs[aiRulesID.Value];
			AI = new ShipAI(aiRules);
			AI.ReadFrom(reader.GetReaderForPath("AI"));
		}
		if (reader.TryReadFromPath<List<SpecialShipComponent>>("SpecialComponents", out var specialComponents))
		{
			foreach (SpecialShipComponent component in specialComponents)
			{
				if (component != null)
				{
					AddSpecialComponent(component);
				}
			}
		}
		if (reader.TryReadFromPath<HashSet<ID<SimObjectSpawner>>>("Tags", out var tags))
		{
			Tags = tags;
		}
		SelfInvulnerable = reader.ReadOptionalFromPath("IsInvulnerable", defaultValue: false);
		Metadata.CullPartMetadata();
		PathContiguity.UpdateContiguity();
	}

	/// <summary>
	/// Disposes any unmanaged resources allocated by this node, its child nodes, and their components.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		OptionalBlueprintRenderer?.Dispose();
		OptionalRedprintRenderer?.Dispose();
		Paths.Dispose();
		IsDisposed = true;
	}

	/// <summary>
	/// Generates the integrity hash for this Ship.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		if (AI != null)
		{
			AI.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		Roles.GetIntegrityHash(iHash);
		Crew.GetIntegrityHash(iHash);
		Jobs.GetIntegrityHash(iHash);
		Parts.GetIntegrityHash(iHash);
		Doors.GetIntegrityHash(iHash);
		Weapons.GetIntegrityHash(iHash);
		Statuses.GetIntegrityHash(iHash);
		PartNetworks.GetIntegrityHash(iHash);
		Commands.GetIntegrityHash(iHash);
		Thrusters.GetIntegrityHash(iHash);
		Sensors.GetIntegrityHash(iHash);
		Physics.GetIntegrityHash(iHash);
		Resources.GetIntegrityHash(iHash);
		ResourceStorages.GetIntegrityHash(iHash);
		Rand.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified special component to this ship.
	/// </summary>
	public void AddSpecialComponent(SpecialShipComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		Components.Add(component);
		_specialComponents.Add(component);
	}

	/// <summary>
	/// Removes the specified special component from this ship.
	/// </summary>\
	public void RemoveSpecialComponent(SpecialShipComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		if (!Components.Remove(component))
		{
			throw new InvalidOperationException("The specified special component was not added to the ship.");
		}
		if (!_specialComponents.Remove(component))
		{
			throw new InvalidOperationException("The specified special component was not added to the ship.");
		}
	}

	/// <summary>
	/// Attempts to retrieve the first SpecialShipComponent of the specified type.
	/// </summary>
	public bool TryGetSpecialComponent<TComponent>([MaybeNullWhen(false)] out TComponent component) where TComponent : SpecialShipComponent
	{
		for (int i = 0; i < _specialComponents.Count; i++)
		{
			if (_specialComponents[i] is TComponent c)
			{
				component = c;
				return true;
			}
		}
		component = null;
		return false;
	}

	/// <summary>
	/// Returns the first SpecialShipComponent of the specified type, throwing an exception if it doesn't exist.
	/// </summary>
	public TComponent GetSpecialComponent<TComponent>() where TComponent : SpecialShipComponent
	{
		if (!TryGetSpecialComponent<TComponent>(out var c))
		{
			throw new InvalidOperationException($"SpecialShipComponent of type {typeof(TComponent)} does not exist.");
		}
		return c;
	}

	/// <summary>
	/// Returns whether this ship exists in the specified simulation.
	/// </summary>
	/// <param name="falseIfNoParts">If true, then this method will return false if the ship has no parts.</param>
	public bool ExistsInSim(SimRoot? sim, bool falseIfNoParts = true, bool allowNullSim = false, bool allowIfJumping = false)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		if (Sim == sim || (allowIfJumping && sim != null && FtlLocalJumpCommand.GetJumpingShips(sim).Contains(this)))
		{
			if (falseIfNoParts)
			{
				return Parts.Count > 0;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Given the specified world-relative point "attached" to the interpolated ship position, returns the equivalent world-relative point attached to the deterministic ship position.
	/// </summary>
	public Halfling.Geometry.Vector2 ConvertWorldPointToDeterministic(Halfling.Geometry.Vector2 point)
	{
		return DetTransformPointToWorld(TransformPointFromWorld(point));
	}

	/// <summary>
	/// Given the specified world-relative point "attached" to the deterministic ship position, returns the equivalent world-relative point attached to the interpolated ship position.
	/// </summary>
	public Halfling.Geometry.Vector2 ConvertWorldPointFromDeterministic(Halfling.Geometry.Vector2 point)
	{
		return TransformPointToWorld(DetTransformPointFromWorld(point));
	}

	/// <summary>
	/// Given the specified world-relative rotation "attached" to the interpolated ship position, returns the equivalent world-relative rotation attached to the deterministic ship position.
	/// </summary>
	public Direction ConvertWorldRotationToDeterministic(Direction rot)
	{
		return DetTransformRotationToWorld(TransformRotationFromWorld(rot));
	}

	/// <summary>
	/// Given the specified world-relative rotation "attached" to the deterministic ship position, returns the equivalent world-relative rotation attached to the interpolated ship position.
	/// </summary>
	public Direction ConvertWorldRotationFromDeterministic(Direction rot)
	{
		return TransformRotationToWorld(DetTransformRotationFromWorld(rot));
	}

	/// <summary>
	/// Transforms the specified point from deterministic ship-relative coordinates to world coordinates.
	/// </summary>
	public Halfling.Geometry.Vector2 DetTransformPointToWorld(Halfling.Geometry.Vector2 point)
	{
		return (point * Scale).RotateAroundOrigin(DetRotation) + DetLocation;
	}

	/// <summary>
	/// Transforms the specified point from world coordinates to deterministic ship-relative coordinates.
	/// </summary>
	public Halfling.Geometry.Vector2 DetTransformPointFromWorld(Halfling.Geometry.Vector2 point)
	{
		return (point - DetLocation).RotateAroundOrigin(0f - (float)DetRotation) / Scale;
	}

	/// <summary>
	/// Transforms the specified shape from deterministic ship-relative coordinates to world coordinates.
	/// </summary>
	public T DetTransformShapeToWorld<T>(T shape) where T : IShape
	{
		return (Matrix.Translation(DetLocation) * Matrix.RotationZ(DetRotation) * Matrix.Scaling(Scale)).TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified shape from world coordinates to deterministic ship-relative coordinates.
	/// </summary>
	public T DetTransformShapeFromWorld<T>(T shape) where T : IShape
	{
		return (Matrix.Scaling(1f / Scale) * Matrix.RotationZ(0f - (float)DetRotation) * Matrix.Translation(-DetLocation)).TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified vector from deterministic ship-relative coordinates to world coordinates.
	/// This method is different than TransformPointToWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Halfling.Geometry.Vector2 DetTransformVectorToWorld(Halfling.Geometry.Vector2 vector)
	{
		return (vector * Scale).RotateAroundOrigin(DetRotation);
	}

	/// <summary>
	/// Transforms the specified vector from world coordinates to deterministic ship-relative coordinates.
	/// This method is different than TransformPointFromWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Halfling.Geometry.Vector2 DetTransformVectorFromWorld(Halfling.Geometry.Vector2 vector)
	{
		return vector.RotateAroundOrigin(0f - (float)DetRotation) / Scale;
	}

	/// <summary>
	/// Transforms the specified rotation from deterministic ship-relative angles to world angles.
	/// </summary>
	public Direction DetTransformRotationToWorld(Direction rotation)
	{
		return rotation + (float)DetRotation;
	}

	/// <summary>
	/// Transforms the specified rotation from world angles to deterministic ship-relative angles.
	/// </summary>
	public Direction DetTransformRotationFromWorld(Direction rotation)
	{
		return rotation - (float)DetRotation;
	}

	/// <summary>
	/// Saves this ship's blueprints and/or aesthetic design to the specified ObjectBits node.
	/// </summary>
	public void SaveDesign(OBNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Version"), 3);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ShipRulesID"), Rules.ID);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Name"), Metadata.PlainShipName);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Author"), Metadata.Author);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Description"), Metadata.Description);
		Roles.WriteTo(App.ObjectBitsSerializer.CreateGenericSerialWriter(node.GetOrMakeChild("Roles")));
		Dictionary<int, HashSet<PartSaveData>> partControlGroups = new Dictionary<int, HashSet<PartSaveData>>();
		int value;
		foreach (KeyValuePair<int, HashSet<PartSaveData>> partControlGroup in Metadata.PartControlGroups)
		{
			partControlGroup.Deconstruct(out value, out var value2);
			int group = value;
			HashSet<PartSaveData> parts = value2;
			foreach (PartSaveData psd in parts)
			{
				if (BlueprintParts.GetExactPart(psd) != null)
				{
					if (!partControlGroups.TryGetValue(group, out var partsInGroup))
					{
						partControlGroups.Add(group, partsInGroup = new HashSet<PartSaveData>());
					}
					partsInGroup.Add(psd);
				}
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PartControlGroups"), partControlGroups);
		Dictionary<(PartSaveData, ID<PartToggleGuiRules>), int> partUIToggleStates = new Dictionary<(PartSaveData, ID<PartToggleGuiRules>), int>();
		foreach (KeyValuePair<(PartSaveData, ID<PartToggleGuiRules>), int> mergedBlueprintState in Metadata.PartUIToggleStates.GetMergedBlueprintStates())
		{
			mergedBlueprintState.Deconstruct(out var key, out value);
			(PartSaveData, ID<PartToggleGuiRules>) tuple = key;
			PartSaveData psd2 = tuple.Item1;
			ID<PartToggleGuiRules> id = tuple.Item2;
			int state = value;
			if (BlueprintParts.GetExactPart(psd2) != null)
			{
				partUIToggleStates.Add((psd2, id), state);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PartUIToggleStates"), partUIToggleStates);
		Dictionary<(PartSaveData, ID<PartColorGuiRules>), Color> partUIColorValues = new Dictionary<(PartSaveData, ID<PartColorGuiRules>), Color>();
		foreach (var (tuple3, color2) in Metadata.PartUIColorValues.GetMergedBlueprintStates())
		{
			PartSaveData psd3 = tuple3.Item1;
			ID<PartColorGuiRules> id2 = tuple3.Item2;
			Color value3 = color2;
			if (BlueprintParts.GetExactPart(psd3) != null)
			{
				partUIColorValues.Add((psd3, id2), value3);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PartUIColorValues"), partUIColorValues);
		Dictionary<PartSaveData, int> crewSourceRoles = new Dictionary<PartSaveData, int>();
		PartSaveData key2;
		foreach (KeyValuePair<PartSaveData, int> crewSourceRole in Metadata.CrewSourceRoles)
		{
			crewSourceRole.Deconstruct(out key2, out value);
			PartSaveData psd4 = key2;
			int roleID = value;
			if (BlueprintParts.GetExactPart(psd4) != null && Roles.GetRoleByID(roleID) != null)
			{
				crewSourceRoles.Add(psd4, roleID);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("CrewSourceRoles"), crewSourceRoles);
		Dictionary<PartSaveData, List<PartSaveData>> crewSourceTargets = new Dictionary<PartSaveData, List<PartSaveData>>();
		PartSaveData key3;
		foreach (KeyValuePair<PartSaveData, PartSaveData> crewSourceTarget in Metadata.CrewSourceTargets)
		{
			crewSourceTarget.Deconstruct(out key2, out key3);
			PartSaveData sourcePsd = key2;
			PartSaveData targetPsd = key3;
			if (BlueprintParts.GetExactPart(sourcePsd) != null && BlueprintParts.GetExactPart(targetPsd) != null)
			{
				if (!crewSourceTargets.TryGetValue(sourcePsd, out var list))
				{
					crewSourceTargets.Add(sourcePsd, list = new List<PartSaveData>());
				}
				list.Add(targetPsd);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("CrewSourceTargets"), crewSourceTargets);
		Dictionary<PartSaveData, List<PartSaveData>> resourceSupplierTargets = new Dictionary<PartSaveData, List<PartSaveData>>();
		foreach (KeyValuePair<PartSaveData, PartSaveData> resourceSupplierTarget in Metadata.ResourceSupplierTargets)
		{
			resourceSupplierTarget.Deconstruct(out key3, out key2);
			PartSaveData supplierPsd = key3;
			PartSaveData targetPsd2 = key2;
			if (BlueprintParts.GetExactPart(supplierPsd) != null && BlueprintParts.GetExactPart(targetPsd2) != null)
			{
				if (!resourceSupplierTargets.TryGetValue(supplierPsd, out var list2))
				{
					resourceSupplierTargets.Add(supplierPsd, list2 = new List<PartSaveData>());
				}
				list2.Add(targetPsd2);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ResourceSupplierTargets"), resourceSupplierTargets);
		Dictionary<IntVector2, ID<ResourceRules>> flexGridTypes = new Dictionary<IntVector2, ID<ResourceRules>>();
		foreach (var (shipCell, resourceType) in Metadata.FlexResourceGridTypes)
		{
			BlueprintPart bp = BlueprintParts[shipCell];
			if (bp?.Rules.FlexResourceGridCells != null)
			{
				IntVector2 rulesCell = bp.Rules.GetRulesRelativeCell(shipCell, bp.Location, bp.Rotation, bp.FlipX);
				if (bp.Rules.FlexResourceGridCells.Contains(rulesCell))
				{
					flexGridTypes.Add(shipCell, resourceType);
				}
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("NewFlexResourceGridTypes"), flexGridTypes);
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> consumptionToggles = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();
		(PartSaveData, ID<PartComponentRules>) key4;
		bool value4;
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> resourceConsumptionToggle in Metadata.ResourceConsumptionToggles)
		{
			resourceConsumptionToggle.Deconstruct(out key4, out value4);
			(PartSaveData, ID<PartComponentRules>) tuple4 = key4;
			PartSaveData psd5 = tuple4.Item1;
			ID<PartComponentRules> id3 = tuple4.Item2;
			bool on = value4;
			if (BlueprintParts.GetExactPart(psd5) != null)
			{
				consumptionToggles.Add((psd5, id3), on);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ResourceConsumptionToggles"), consumptionToggles);
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> supplyToggles = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> resourceSupplyToggle in Metadata.ResourceSupplyToggles)
		{
			resourceSupplyToggle.Deconstruct(out key4, out value4);
			(PartSaveData, ID<PartComponentRules>) tuple5 = key4;
			PartSaveData psd6 = tuple5.Item1;
			ID<PartComponentRules> id4 = tuple5.Item2;
			bool on2 = value4;
			if (BlueprintParts.GetExactPart(psd6) != null)
			{
				supplyToggles.Add((psd6, id4), on2);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ResourceSupplyToggles"), supplyToggles);
		ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTargets = new ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData>();
		(PartSaveData, ID<PartComponentRules>) key5;
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTarget in Metadata.WeaponSelfTargets)
		{
			weaponSelfTarget.Deconstruct(out key5, out key2);
			(PartSaveData, ID<PartComponentRules>) tuple6 = key5;
			PartSaveData psd7 = tuple6.Item1;
			ID<PartComponentRules> id5 = tuple6.Item2;
			PartSaveData target = key2;
			if (BlueprintParts.GetExactPart(psd7) != null && BlueprintParts.GetExactPart(target) != null)
			{
				weaponSelfTargets.Add((psd7, id5), target);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("WeaponSelfTargets"), weaponSelfTargets);
		Dictionary<(PartSaveData, ID<PartComponentRules>), int?> directControlBindings = new Dictionary<(PartSaveData, ID<PartComponentRules>), int?>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), int?> weaponDirectControlBinding in Metadata.WeaponDirectControlBindings)
		{
			weaponDirectControlBinding.Deconstruct(out key5, out var value5);
			(PartSaveData, ID<PartComponentRules>) tuple7 = key5;
			PartSaveData psd8 = tuple7.Item1;
			ID<PartComponentRules> id6 = tuple7.Item2;
			int? binding = value5;
			if (BlueprintParts.GetExactPart(psd8) != null)
			{
				directControlBindings.Add((psd8, id6), binding);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("WeaponDirectControlBindings"), directControlBindings);
		Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverages = new Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverage in Metadata.CustomWeaponCoverages)
		{
			customWeaponCoverage.Deconstruct(out key5, out var value6);
			(PartSaveData, ID<PartComponentRules>) tuple8 = key5;
			PartSaveData psd9 = tuple8.Item1;
			ID<PartComponentRules> id7 = tuple8.Item2;
			MPValue<WeaponCoverage> coverage = value6;
			if (coverage.Confirmed != default(WeaponCoverage) && BlueprintParts.GetExactPart(psd9) != null)
			{
				customWeaponCoverages.Add((psd9, id7), coverage);
			}
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("CustomWeaponCoverages"), customWeaponCoverages);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Parts"), BlueprintParts.GetSaveData());
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Doors"), BlueprintDoors.GetSaveData());
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("FlightDirection"), Metadata.FlightDirection.Displayed);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildMirrorEnabled"), Metadata.BuildMirrorEnabled);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildMirrorAxis"), Metadata.BuildMirrorAxis);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildCenterlineX"), Metadata.BuildCenterlineX, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildCenterlineY"), Metadata.BuildCenterlineY, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildCenterlineNESW"), Metadata.BuildCenterlineNESW, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BuildCenterlineNWSE"), Metadata.BuildCenterlineNWSE, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("FormationOrder"), Metadata.FormationOrder);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("RoofBaseColor"), Metadata.RoofBaseColor);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("RoofBaseTexture"), Metadata.RoofBaseTexture?.CreateParams.FilePath.FilenameWithoutExtension, typeof(string));
		for (int layer = 0; layer < Metadata.RoofDecalColors.Length; layer++)
		{
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild($"RoofDecalColor{layer + 1}"), Metadata.RoofDecalColors[layer]);
		}
		for (int i = 0; i < DecalLayers.Length; i++)
		{
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild($"Decals{i + 1}"), DecalLayers[i].GetSaveData());
		}
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintMirrorEnabled"), Metadata.PaintMirrorEnabled);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintMirrorAxis"), Metadata.PaintMirrorAxis);
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintCenterlineX"), Metadata.PaintCenterlineX, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintCenterlineY"), Metadata.PaintCenterlineY, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintCenterlineNESW"), Metadata.PaintCenterlineNESW, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("PaintCenterlineNWSE"), Metadata.PaintCenterlineNWSE, typeof(Range<int>?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("DefaultAttackRadius"), Metadata.DefaultAttackRadius.Displayed, typeof(float?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("DefaultAttackRotation"), Metadata.DefaultAttackRotation.Displayed, typeof(Direction?));
		App.ObjectBitsSerializer.Write(node.GetOrMakeChild("DefaultAttackFollowAngle"), Metadata.DefaultAttackFollowAngle.Displayed, typeof(Direction?));
		if (Metadata.BannedResourceTypes != null)
		{
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild("BannedResourceTypes"), Metadata.BannedResourceTypes);
		}
		if (Metadata.ResourceLimits != null)
		{
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ResourceLimits"), Metadata.ResourceLimits);
		}
		if (Metadata.ResourceDesires != null)
		{
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild("ResourceDesires"), Metadata.ResourceDesires);
		}
	}

	/// <summary>
	/// Saves this ship's blueprints and/or aesthetic design to the specified Stream.
	/// </summary>
	public void SaveDesign(Stream stream)
	{
		stream.WriteHeader(SAVE_FILE_HEADER);
		OBNode node = new OBNode();
		SaveDesign(node);
		using GZipStream gz = new GZipStream(stream, CompressionLevel.Optimal, leaveOpen: true);
		node.WriteTo(gz);
	}

	/// <summary>
	/// Saves this ship's blueprints and/or aesthetic design to a TextureData object.
	/// </summary>
	/// <returns>The newly-created TextureData object.</returns>
	public TextureData SaveDesignToTextureData()
	{
		TextureData ret = null;
		using MemoryStream ms = new MemoryStream();
		SaveDesign(ms);
		IntVector2 bmpSize = new IntVector2(512, 512);
		while (TextureDataStream.GetMaxLengthForPixelSize(bmpSize.X, bmpSize.Y, 1, 1, 1) < ms.Length)
		{
			bmpSize *= 2;
		}
		bool finished = false;
		App.Director.ExecuteOnMainThread(() =>
		{
			if (!IsDisposed)
			{
				using RenderTarget renderTarget = App.Graphics.CreateRenderTarget(bmpSize);
				if (PhysicalMatchesBlueprints)
				{
					ConstructionManager? optionalConstructionManager = OptionalConstructionManager;
					if (optionalConstructionManager == null || !optionalConstructionManager.HasAnyNonRepairsQueued)
					{
						Renderer.CaptureScreenShot(renderTarget, showRoof: true);
						goto IL_0071;
					}
				}
				BlueprintRenderer.CaptureScreenShot(renderTarget);
				goto IL_0071;
				IL_0071:
				using (App.Graphics.BeginDraw())
				{
					ret = renderTarget.ToData();
				}
			}
			else
			{
				ret = new TextureData(bmpSize);
				ret.Clear(IntColor.Black);
			}
			finished = true;
		});
		while (!finished)
		{
			Thread.Sleep(0);
		}
		using TextureDataStream textSteam = new TextureDataStream(ret, setZeroLength: true, 1, 1, 1);
		textSteam.Write(ms.GetBuffer(), 0, (int)ms.Length);
		return ret;
	}

	/// <summary>
	/// Saves this ship's blueprints and/or aesthetic design to the specified file.
	/// </summary>
	/// <param name="dialogOnError">If true, instead of crashing, the game will show an error dialog.</param>
	public void SaveDesignAs(string filepath, bool dialogOnError, out bool error)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		error = false;
		try
		{
			string directory = Path.GetDirectoryName(filepath);
			if (directory != null)
			{
				Directory.CreateDirectory(directory);
			}
			using TextureData data = SaveDesignToTextureData();
			using FileStream file = _OpenFileStream();
			data.SaveTo(file, ImageFileFormat.Png);
			Metadata.HasUnsavedChanges = false;
		}
		catch (Exception ex) when (dialogOnError)
		{
			Logger.Log(ex.ToString());
			ErrorReporter.OnException(ex);
			if (ex is UnauthorizedAccessException)
			{
				OneButtonDialog.Show(Strings.FormatText("Misc/SaveShipUnauthorizedAccess", StringTools.EscapeForXml(filepath), StringTools.EscapeForXml(ex.Message)));
			}
			else
			{
				OneButtonDialog.Show(Strings.FormatText("Misc/SaveShipError", StringTools.EscapeForXml(filepath), StringTools.EscapeForXml(ex.Message)));
			}
			error = true;
		}
		FileStream _OpenFileStream()
		{
			int triesRemaining = 10;
			while (true)
			{
				triesRemaining--;
				try
				{
					return new FileStream(filepath, FileMode.Create, FileAccess.Write);
				}
				catch (IOException ex2) when (ex2.HResult == -2147024864)
				{
					if (triesRemaining <= 0)
					{
						throw;
					}
					Thread.Sleep(250);
				}
			}
		}
	}

	/// <summary>
	/// Displays a dialog that allows the player to save this ship design.
	/// </summary>
	/// <returns>True if the ship was successfully saved.</returns>
	public async Task<bool> ShowSaveDialog(bool renameShip)
	{
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Save, Metadata.PlainShipName);
		if (filename != null)
		{
			SaveDesignAs(filename, dialogOnError: true, out var error);
			if (renameShip && !error)
			{
				string newName = GetNameFromFilename(filename);
				if (Game != null)
				{
					Game.NetManager.EnqueueInput(new MPSetShipInfoInput(this, newName, Metadata.Author, Metadata.Description));
				}
				else
				{
					Metadata.PlainShipName = newName;
				}
			}
			return !error;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship gives sight for the specified team.
	/// </summary>
	public bool GivesSightFor(int team)
	{
		bool? flag = SpecialSightProvider?.GivesSightFor(team);
		if (!flag.HasValue)
		{
			if (team != Metadata.Team)
			{
				return team == -4;
			}
			return true;
		}
		return flag == true;
	}

	/// <summary>
	/// Returns whether this ship is within sight of any of the specified team's ships.
	/// </summary>
	public bool IsWithinSightOfTeam(int team)
	{
		if (Sim == null)
		{
			return false;
		}
		if (team == -5)
		{
			return true;
		}
		bool? flag = SpecialSightProvider?.IsWithinSightOf(team);
		if (flag.HasValue)
		{
			return flag == true;
		}
		if (GivesSightFor(team) && Sim.Mode.DoesShipHaveSight(this))
		{
			return true;
		}
		if (Sim.Ships.TeamSightCirclesIntersectWith(team, DetWorldBoundingCircle, deterministic: true, IsHiddenToSight))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is within sight of any of the specified player's team's ships.
	/// </summary>
	public bool IsWithinSightOfPlayer(int playerIndex)
	{
		if (Game == null)
		{
			return false;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		return IsWithinSightOfTeam(team);
	}

	/// <summary>
	/// Returns whether this ship is within sight of the specified faction.
	/// </summary>
	public bool IsWithinSightOfFaction(FactionRules faction)
	{
		if (!IsWithinSightOfPlayer(faction.MilitaryPlayerIndex))
		{
			return IsWithinSightOfPlayer(faction.MilitaryPlayerIndex);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this ship is within radar range of any of the specified team's ships.
	/// </summary>
	public bool IsWithinRadarOfTeam(int team)
	{
		bool? flag = SpecialSightProvider?.IsWithinRadarOf(team);
		if (flag.HasValue)
		{
			return flag == true;
		}
		if (GivesSightFor(team) && Sim.Mode.DoesShipHaveSight(this))
		{
			return true;
		}
		if (Sim.Ships.TeamRadarCirclesIntersectWith(team, DetWorldBoundingCircle, deterministic: true, IsHiddenToRadar))
		{
			return true;
		}
		if (IsHiddenToRadar.HasValue && IsWithinSightOfTeam(team))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is within radar range of any of the specified player's team's ships.
	/// </summary>
	public bool IsWithinRadarOfPlayer(int playerIndex)
	{
		if (Game == null)
		{
			return false;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		return IsWithinRadarOfTeam(team);
	}

	/// <summary>
	/// Resets the values cached by this ship. Should be called every frame after updating.
	/// </summary>
	public void ResetCaches()
	{
		_inSightOfLocalPlayer = null;
		IsSignificant = !IsJunk && Sim.Mode.IsShipSignificant(this);
	}

	/// <summary>
	/// Returns whether this ship is enemies with the specified ship.
	/// </summary>
	public bool IsEnemiesWith(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship != this && Sim != null)
		{
			return Sim.Mode.AreEnemies(Metadata.PlayerIndex, ship.Metadata.PlayerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is enemies with the specified player.
	/// </summary>
	public bool IsEnemiesWith(int playerIndex)
	{
		return Sim?.Mode.AreEnemies(Metadata.PlayerIndex, playerIndex) ?? false;
	}

	/// <summary>
	/// Returns whether this ship is allies with the specified ship.
	/// </summary>
	public bool IsAlliesWith(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship != this)
		{
			if (Sim != null)
			{
				return Sim.Mode.AreAllies(Metadata.PlayerIndex, ship.Metadata.PlayerIndex);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this ship is allies with the specified player.
	/// </summary>
	public bool IsAlliesWith(int playerIndex)
	{
		return Sim?.Mode.AreAllies(Metadata.PlayerIndex, playerIndex) ?? false;
	}

	/// <summary>
	/// Returns whether this ship belongs to the same player as the specified ship.
	/// </summary>
	public bool IsSamePlayerAs(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship != this)
		{
			if (Sim != null)
			{
				return Sim.Mode.AreSamePlayer(Metadata.PlayerIndex, ship.Metadata.PlayerIndex);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this ship belongs to the same player as other ships with the specified index.
	/// </summary>
	public bool IsSamePlayerAs(int playerIndex)
	{
		return Sim?.Mode.AreSamePlayer(Metadata.PlayerIndex, playerIndex) ?? false;
	}

	/// <summary>
	/// Returns whether this ship can be damaged by the specified ship.
	/// </summary>
	/// <param name="healthType">The type of health being damaged, or null if unknown to use the most permissive type of health.</param>
	public bool CanBeDamagedBy(Ship ship, Ship? target, HealthType? healthType = null)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (Sim == null)
		{
			return false;
		}
		if (Sim.Mode.CanDamage(ship.Metadata.PlayerIndex, Metadata.PlayerIndex, healthType, target == this, ship == this))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship can be damaged by the specified player index.
	/// </summary>
	/// <param name="healthType">The type of health being damaged, or null if unknown to use the most permissive type of health.</param>
	public bool CanBeDamagedBy(int playerIndex, Ship? target, HealthType? healthType = null)
	{
		if (Sim == null)
		{
			return false;
		}
		if (Sim.Mode.CanDamage(playerIndex, Metadata.PlayerIndex, healthType, target == this, isSameShip: false))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship can be attacked by the specified ship.
	/// </summary>
	/// <param name="allowSelfTarget">If true, the ship can target itself if the game mode allows ships to target same-player ships.</param>
	public bool CanBeAttackedBy(Ship ship, bool allowSelfTarget = false)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (allowSelfTarget || ship != this)
		{
			return Sim?.Mode.CanAttack(ship.Metadata.PlayerIndex, Metadata.PlayerIndex) ?? false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship can be attacked by the specified player.
	/// </summary>
	public bool CanBeAttackedBy(int playerIndex)
	{
		return Sim?.Mode.CanAttack(playerIndex, Metadata.PlayerIndex) ?? false;
	}

	/// <summary>
	/// Gets whether this ship can be salvaged by the local player.
	/// </summary>
	public bool CanBeSalvagedByLocalPlayer(bool allowSalvageOwnShip)
	{
		return Sim.Mode.CanSalvage(Game.LocalPlayerIndex, this, allowSalvageOwnShip);
	}

	/// <summary>
	/// Returns whether right-clicking this ship with the specified ship being commanded should default to attacking it.
	/// </summary>
	public bool DefaultToAttackFrom(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.Commands.CanExecuteCommands && CanBeAttackedBy(ship))
		{
			return IsEnemiesWith(ship);
		}
		return false;
	}

	/// <summary>
	/// Gets whether this ship is a jump point for the parameter ship
	/// </summary>
	public bool IsUsableFtlPointFor(int playerIndex)
	{
		if (IsAlliesWith(playerIndex) && FtlBeacon.HasOnShip(this) && !Nebulas.ProhibitFtlJumpIn)
		{
			return true;
		}
		return SpecialShipIndicator?.IsUsableFtlPointFor(playerIndex) ?? false;
	}

	/// <summary>
	/// Writes the current state of this ship to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("UniqueID", UniqueID);
		Roles.WriteTo(writer.GetWriterForPath("Roles"));
		Metadata.WriteTo(writer.GetWriterForPath("Metadata"));
		Parts.WriteTo(writer.GetWriterForPath("Parts"));
		Doors.WriteTo(writer.GetWriterForPath("Doors"));
		Crew.WriteTo(writer.GetWriterForPath("Crew"));
		Resources.WriteTo(writer.GetWriterForPath("Resources"));
		writer.WriteToPath("ResourceStorages", ResourceStorages);
		Jobs.WriteTo(writer.GetWriterForPath("Jobs"));
		Physics.WriteTo(writer.GetWriterForPath("Physics"));
		Commands.WriteTo(writer.GetWriterForPath("Commands"));
		Weapons.WriteTo(writer.GetWriterForPath("Weapons"));
		BlueprintParts.WriteTo(writer.GetWriterForPath("BlueprintParts"));
		BlueprintDoors.WriteTo(writer.GetWriterForPath("BlueprintDoors"));
		DestroyedParts.WriteTo(writer.GetWriterForPath("DestroyedParts"));
		DestroyedDoors.WriteTo(writer.GetWriterForPath("DestroyedDoors"));
		OptionalConstructionManager?.WriteTo(writer.GetWriterForPath("ConstructionManager"));
		for (int layer = 0; layer < DecalLayers.Length; layer++)
		{
			DecalLayers[layer].WriteTo(writer.GetWriterForPath($"Decals{layer + 1}"));
		}
		writer.WriteToPath("Statuses", Statuses);
		writer.WriteToPath("Rand", Rand);
		if (AI != null)
		{
			writer.WriteToPath("AIType", AI.Rules.ID);
			AI.WriteTo(writer.GetWriterForPath("AI"));
		}
		else
		{
			writer.WriteToPath("AIType", null, typeof(ID<ShipAIRules>?));
		}
		writer.WriteToPath("SpecialComponents", _specialComponents);
		writer.WriteToPath("IsInvulnerable", SelfInvulnerable);
		if (Tags != null)
		{
			writer.WriteToPath("Tags", Tags);
		}
	}

	/// <summary>
	/// Causes the ship's physical parts and doors to immediately match its blueprints.
	/// </summary>
	public void MatchPhysicalToBlueprints(bool adjustCrew = false, bool builtByPlayer = false)
	{
		ClearDestroyed();
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(this);
		sui.MatchPhysicalToBlueprints();
		sui.Apply(ConstructionMode.InstantFree, destroyBlocking: false, builtByPlayer, updateDestroyed: true);
		if (adjustCrew)
		{
			Crew.AdjustCrewPopulation();
		}
	}

	/// <summary>
	/// Causes the ship's blueprints to immediately match its current physical state.
	/// </summary>
	/// <param name="matchDestroyed">If true, the blueprints won't just match the current physical state of the ship, but any destroyed parts and doors as well.</param>
	public void MatchBlueprintsToPhysical(bool matchDestroyed)
	{
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(this);
		sui.MatchBlueprintsToPhysical(matchDestroyed);
		sui.Apply();
	}

	/// <summary>
	/// Removes all blueprints from the ship.
	/// </summary>
	public void ClearBlueprints()
	{
		BlueprintDoors.Clear();
		BlueprintParts.Clear();
	}

	/// <summary>
	/// Removes all of the tracked destroyed parts and doors from the ship.
	/// </summary>
	public void ClearDestroyed()
	{
		DestroyedDoors.Clear();
		DestroyedParts.Clear();
	}

	/// <summary>
	/// Returns whether constructing to match blueprints is equivalent to rebuilding destroyed parts.
	/// </summary>
	public bool ConstructionEqualsRebuild()
	{
		if (!_constructionEqualsRebuildHandlersRegistered)
		{
			Doors.DoorsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			BlueprintDoors.DoorsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			DestroyedDoors.DoorsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			Parts.PartsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			BlueprintParts.PartsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			DestroyedParts.PartsChanged += delegate
			{
				_constructionEqualsRebuild = null;
			};
			ConstructionManager cm = OptionalConstructionManager;
			if (cm != null)
			{
				cm.PartConstructionQueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.PartConstructionUnqueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.PartDeconstructionQueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.PartDeconstructionUnqueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.DoorConstructionQueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.DoorConstructionUnqueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.DoorDeconstructionQueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
				cm.DoorDeconstructionUnqueued += delegate
				{
					_constructionEqualsRebuild = null;
				};
			}
			_constructionEqualsRebuildHandlersRegistered = true;
		}
		bool valueOrDefault = _constructionEqualsRebuild == true;
		if (!_constructionEqualsRebuild.HasValue)
		{
			valueOrDefault = _ConstructionEqualsRebuild();
			_constructionEqualsRebuild = valueOrDefault;
			return valueOrDefault;
		}
		return valueOrDefault;
		bool _ConstructionEqualsRebuild()
		{
			if (Doors.UnmatchedDoors.Count > 0)
			{
				return false;
			}
			if (DestroyedDoors.Count != BlueprintDoors.UnmatchedDoors.Count || BlueprintDoors.UnmatchedDoors.Any((BlueprintDoor d) => DestroyedDoors.GetExactDoor(d) == null))
			{
				return false;
			}
			if (Parts.UnmatchedParts.Any((Part p) => !p.IsUnderlyingOfDestroyed))
			{
				return false;
			}
			if (DestroyedParts.Count != BlueprintParts.UnmatchedParts.Count || BlueprintParts.UnmatchedParts.Any((BlueprintPart p) => DestroyedParts.GetExactPart(p) == null))
			{
				return false;
			}
			ConstructionManager cm2 = OptionalConstructionManager;
			if (cm2 != null)
			{
				if (cm2.QueuedDoorConstructions.Any((QueuedDoorConstruction qdc) => BlueprintDoors.GetExactDoor(qdc.Door) == null))
				{
					return false;
				}
				if (cm2.QueuedPartConstructions.Any((QueuedPartConstruction qpc) => !qpc.IsUnderlying && BlueprintParts.GetExactPart(qpc.Part) == null))
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Causes this ship to self-destruct.
	/// </summary>
	public void SelfDestruct(Time duration, bool forceAllParts)
	{
		if (IsSelfDestructing)
		{
			return;
		}
		IsSelfDestructing = true;
		using TempList<Part> parts = TempList<Part>.Alloc(Parts);
		foreach (Part part in parts)
		{
			if (forceAllParts || part.Rules.IsSelfDestructible)
			{
				part.SelfDestruct(0f, duration);
			}
		}
	}

	/// <summary>
	/// Initializes the entire ship to its ready state.
	/// </summary>
	public void InitializeToMax(bool fillResources = true, bool teleportCrew = true)
	{
		PathContiguity.UpdateContiguity();
		using TempList<ResourceStorage> storageComponents = TempList<ResourceStorage>.Alloc();
		using TempList<TypedResourceGrid> typedGridComponents = TempList<TypedResourceGrid>.Alloc();
		using TempList<FlexResourceGrid> flexGridComponents = TempList<FlexResourceGrid>.Alloc();
		using TempList<PartCrew> crewComponents = TempList<PartCrew>.Alloc();
		foreach (Part part in Parts)
		{
			foreach (PartComponent pc in part.Components)
			{
				if (pc is ResourceStorage storage)
				{
					storageComponents.Add(storage);
				}
				else if (pc is TypedResourceGrid trg)
				{
					typedGridComponents.Add(trg);
				}
				else if (pc is FlexResourceGrid frg)
				{
					flexGridComponents.Add(frg);
				}
				else if (pc is PartCrew crew)
				{
					crewComponents.Add(crew);
				}
			}
		}
		if (fillResources)
		{
			foreach (ResourceStorage storage2 in storageComponents)
			{
				if (storage2.Ship == this)
				{
					storage2.InitializeToMax();
				}
			}
			foreach (TypedResourceGrid trg2 in typedGridComponents)
			{
				if (trg2.Ship == this)
				{
					trg2.InitializeToMax();
				}
			}
			foreach (FlexResourceGrid frg2 in flexGridComponents)
			{
				if (frg2.Ship == this)
				{
					frg2.InitializeToMax();
				}
			}
		}
		if (!teleportCrew)
		{
			return;
		}
		crewComponents.RemoveAll((PartCrew partCrew) => partCrew.Ship != this || !partCrew.IsPrerequisiteBeforeCrewingMet);
		bool assigned;
		do
		{
			assigned = false;
			foreach (PartCrew crew2 in crewComponents)
			{
				assigned = crew2.AssignInitialCrew() | assigned;
			}
		}
		while (assigned);
		foreach (PartCrew crew3 in crewComponents)
		{
			crew3.TeleportAssignedCrew();
		}
	}

	/// <summary>
	/// Immediately updates the validity of this ship's blueprints.
	/// </summary>
	/// <returns>Whether the blueprints are currently valid.</returns>
	public bool UpdateBlueprintValidity()
	{
		BlueprintParts.UpdateValidity();
		BlueprintDoors.UpdateValidity();
		_needsBlueprintValidityCheck = false;
		return AreBlueprintsValid;
	}

	/// <summary>
	/// Queues this ship for a blueprint validity update.
	/// </summary>
	public void SetNeedsBlueprintValidityUpdate(bool forceEnqueue = false)
	{
		if (!((!_needsBlueprintValidityCheck && !BlueprintParts.IsDoingTempValidityCheckUpdate) | forceEnqueue))
		{
			return;
		}
		_needsBlueprintValidityCheck = true;
		Sim?.EnqueueNonDeterministic(() =>
		{
			if (_needsBlueprintValidityCheck)
			{
				UpdateBlueprintValidity();
			}
		}, force: true);
	}

	/// <summary>
	/// Returns the total cost to construct an identical ship from its blueprints, including crew and resources.
	/// </summary>
	public int GetTotalBlueprintCost()
	{
		return BlueprintParts.TotalMoneyValue + BlueprintParts.GetTotalStoredResourceValue() + BlueprintDoors.TotalMoneyValue + BlueprintParts.TotalCrewCapacity * GameApp.Rules.Crew.CostPerCrew;
	}

	/// <summary>
	/// Called when this ship is about to enter stasis.
	/// </summary>
	/// <returns>True if the ship should be put into normal stasis. False if the ship itself will handle any special stasis actions.</returns>
	public bool OnEnteringStasis()
	{
		ISpecialStasisHandler? specialStasisHandler = SpecialStasisHandler;
		if (specialStasisHandler == null || specialStasisHandler.OnEnteringStasis())
		{
			DoPreStasisActions();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Performs any actions as necessary before this ship enters stasis.
	/// </summary>
	public void DoPreStasisActions()
	{
		Resources.InstantlyFinishInProgressTrades();
		if (Crew.OffShipAssigned.Count > 0)
		{
			foreach (CrewSoul c in new List<CrewSoul>(Crew.OffShipAssigned))
			{
				c.ResetToSource();
			}
		}
		foreach (ShipCrew sc in new List<ShipCrew>(Crew.OnShipUnassigned))
		{
			sc.Soul.ResetToSource();
		}
		Commands.Clear();
		foreach (Weapon w in Weapons)
		{
			w.ExplicitTargets.Clear(refreshSelfTargetMetadata: false);
		}
		Resources.ClearAllManualExternalTransferJobs();
		Resources.ClearAllSalvageJobs();
		AI?.OnEnteringStasis();
	}

	/// <summary>
	/// Should be called immediately before this ship makes an FTL jump.
	/// </summary>
	public void OnBeforeFtlJump()
	{
		BeforeFtlJump?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Should be called when a multiplayer game is resynced to copy any local data from the old ship as needed.
	/// </summary>
	public void OnResyncedFrom(Ship fromShip)
	{
		Commands.OnResyncedFrom(fromShip.Commands);
		Weapons.OnResyncedFrom(fromShip.Weapons);
		Jobs.OnResyncedFrom(fromShip.Jobs);
	}

	/// <summary>
	/// Applies damage over an entire ship.
	/// </summary>
	public void ApplyContinuousDamage(float damageChancePerPart, float damageFractionPerPart, MultiMediaEffectRules? mediaEffects = null, Predicate<Part>? partFilter = null, int minHealthRemaining = 0)
	{
		TempList<Part> partsToDamage = TempList<Part>.Alloc();
		try
		{
			using TempList<Part> eligibleParts = TempList<Part>.Alloc();
			int partCount = ((partFilter != null) ? Enumerable.Count(Parts, (Part p) => partFilter(p)) : Parts.Count);
			for (float count = damageChancePerPart * (float)partCount; count > 0f; count--)
			{
				if (eligibleParts.Count == 0)
				{
					_DamageParts();
					_GetEligibleParts(eligibleParts);
					if (eligibleParts.Count == 0)
					{
						return;
					}
				}
				if (count > 1f || Sim.Rand.Single() < count)
				{
					int i = Sim.Rand.Int32(0, eligibleParts.Count - 1);
					Part part = eligibleParts[i];
					eligibleParts.RemoveAt(i);
					partsToDamage.Add(part);
				}
			}
			_DamageParts();
		}
		finally
		{
			if (partsToDamage != null)
			{
				((IDisposable)partsToDamage).Dispose();
			}
		}
		void _DamageParts()
		{
			for (int j = 0; j < partsToDamage.Count; j++)
			{
				Part part2 = partsToDamage[j];
				if (mediaEffects != null)
				{
					Halfling.Geometry.Vector2 partCenter = TransformPointToWorld(((Rect)part2.Rect).Center);
					Direction partRot = TransformRotationToWorld(part2.Direction);
					MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(mediaEffects, Sim, partCenter, partRot, WorldUniformScale);
					fx.Parameters.FrameOfReference = Physics.Body.GetLinearVelocityFromWorldPoint(partCenter);
					fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
					fx.Parameters.Intensity = damageFractionPerPart;
					fx.Parameters.HitPart = part2;
					fx.PlayOneShot();
				}
				int damage = (int)Mathx.Ceiling(damageFractionPerPart * (float)part2.Rules.MaxHealth);
				int newHealth = Mathx.Max(part2.Health - damage, minHealthRemaining);
				damage = part2.Health - newHealth;
				part2.OnHit(damage);
			}
			partsToDamage.Clear();
		}
		void _GetEligibleParts(IList<Part> parts)
		{
			float highestHealthFrac = 0f;
			foreach (Part part2 in Parts)
			{
				if (partFilter == null || partFilter(part2))
				{
					float healthFrac = (float)part2.Health / (float)part2.Rules.MaxHealth;
					if (healthFrac >= highestHealthFrac)
					{
						if (healthFrac > highestHealthFrac)
						{
							highestHealthFrac = healthFrac;
							parts.Clear();
						}
						parts.Add(part2);
					}
				}
			}
		}
	}

	/// <summary>
	/// Makes this ship invulnerable for the specified duration.
	/// Any pieces that split off will also be invulnerable until the original duration runs out.
	/// </summary>
	public async void SetTemporaryInvulnerability(Time duration)
	{
		if (duration <= Time.Zero)
		{
			return;
		}
		using (Game?.BlockGameSaving())
		{
			TempList<Ship> ships = TempList<Ship>.Alloc();
			try
			{
				_MakeInvulnerable(this);
				await Sim.UntilLogicalTimeElapsed(duration);
				foreach (Ship ship in ships)
				{
					ship.SelfInvulnerable = false;
					ship.StructureContiguity.ShipSplit -= _OnShipSplit;
				}
			}
			finally
			{
				if (ships != null)
				{
					((IDisposable)ships).Dispose();
				}
			}
			void _MakeInvulnerable(Ship ship2)
			{
				ship2.SelfInvulnerable = true;
				ships.Add(ship2);
				ship2.StructureContiguity.ShipSplit += _OnShipSplit;
			}
			void _OnShipSplit(Ship oldShip, Ship newShip)
			{
				_MakeInvulnerable(newShip);
			}
		}
	}

	/// <summary>
	/// Returns the string representation of this node.
	/// </summary>
	public override string ToString()
	{
		return $"{{Ship: {Name} #{UniqueID}}}";
	}

	/// <summary>
	/// Gets the world-relative bounding circle of this ship, extended by the specified amount (in ship-scaled units).
	/// </summary>
	public Circle GetWorldBoundingCircle(float extend = 2f)
	{
		return Parts.GetWorldBoundingCircle(extend);
	}

	/// <summary>
	/// Gets the world-relative bounding radius of this ship, extended by the specified amount.
	/// </summary>
	public float GetWorldBoundingRadius(float extend)
	{
		return Parts.GetWorldBoundingRadius(extend);
	}

	/// <summary>
	/// Returns the current allegiance color for this ship as it should be displayed to the local player.
	/// </summary>
	public Color GetAllegianceColor(bool brightenNeutral = false)
	{
		if (IsLocalPlayerShip)
		{
			return Settings.GetCurrentPlayerColor();
		}
		if (IsEnemiesWithLocalPlayer)
		{
			return Settings.GetCurrentEnemyColor();
		}
		if (IsAlliesWithLocalPlayer)
		{
			return Settings.GetCurrentAllyColor();
		}
		if (!brightenNeutral)
		{
			return Settings.GetCurrentNeutralColor();
		}
		return Settings.GetCurrentNeutralColor().Brighten();
	}

	/// <summary>
	/// Focuses the player's camera on this ship.
	/// </summary>
	public async void FocusCamera(bool playSound = true)
	{
		GameRoot game = Game;
		if (game != null && game.ShowMap)
		{
			if (Game.IsDoingNodeJump)
			{
				return;
			}
			Game.JumpToNode(Game.CurrentMapNode, doFtlAnimation: false);
			while (Game.MapDisplayFactor > 0f)
			{
				await Game.UntilInput();
			}
		}
		Sim.Camera.ViewController.FocusOn(this, append: false, playSound, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Returns whether and how this Ship is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(out Mission? mission)
	{
		if (Game?.Mode is CareerGameModeManager mode)
		{
			return mode.Missions.GetMissionAssociation(this, out mission);
		}
		mission = null;
		return MissionAssociation.None;
	}

	/// <summary>
	/// Adds the specified label to this ship.
	/// </summary>
	public void AddLabel(string label)
	{
		HashSet<string> labels = s_labels.GetOrCreateValue(this);
		labels.Add(label);
	}

	/// <summary>
	/// Removes the specified label from this ship.
	/// </summary>
	public bool RemoveLabel(string label)
	{
		if (s_labels.TryGetValue(this, out HashSet<string> labels))
		{
			return labels.Remove(label);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship has the specified label.
	/// </summary>
	public bool HasLabel(string label)
	{
		if (s_labels.TryGetValue(this, out HashSet<string> labels))
		{
			return labels.Contains(label);
		}
		return false;
	}

	/// <summary>
	/// Asserts to make sure the calling thread is the current ship thread.
	/// </summary>
	[Conditional("DEBUG")]
	public void AssertOnShipThread()
	{
	}

	bool ITarget.ExistsInSim(SimRoot? sim, bool allowNullSim)
	{
		return ExistsInSim(sim, falseIfNoParts: true, allowNullSim);
	}

	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		if (ExistsInSim((SimRoot)scene) || IsSelected)
		{
			if (!ShowOnMinimap)
			{
				return IsWithinSightOfLocalPlayer;
			}
			return true;
		}
		return false;
	}

	bool IFrameOfReference.ExistsInScene(SceneRoot scene)
	{
		return ((IFocusTarget)this).ExistsInScene(scene);
	}

	bool IFrameOfReference.ShouldCancel(BaseViewController viewController)
	{
		if (viewController.IsFocusedOnShipOrParts(this, only: true))
		{
			return false;
		}
		return !new Circle(Parts.WorldCenter, IsWithinSightOfLocalPlayer ? Parts.WorldBoundingRadius : 0.1f).Contains(viewController.Node.WorldLocation);
	}

	Halfling.Geometry.Vector2 IFrameOfReference.GetVelocityAtWorldPoint(Halfling.Geometry.Vector2 point)
	{
		return Physics.Body?.GetLinearVelocityFromWorldPoint(point) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
	}

	bool IFrameOfRotation.ExistsInScene(SceneRoot scene)
	{
		return ((IFocusTarget)this).ExistsInScene(scene);
	}

	bool IFrameOfRotation.ShouldCancel(BaseViewController viewController)
	{
		return ((IFrameOfReference)this).ShouldCancel(viewController);
	}

	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		return Parts.IntersectsWithWorldShape(rr);
	}

	void IDeletableSimObject.DeleteSelf()
	{
		Sim.Ships.Remove(this, dispose: true, handleLostShip: true);
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Halfling.Geometry.Vector2 localCenter, Direction localRot, float localScale)
	{
		Circle c = new Circle(in localCenter, WorldBoundingRadius);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(c, ships, approximate: false, null, (Ship s) => s != this);
		if (ships.Count > 0)
		{
			return false;
		}
		Rotation = localRot;
		WorldCenter = localCenter;
		Physics.Body.Position = WorldLocation;
		Physics.Body.Rotation = localRot;
		Physics.Body.AngularVelocity = 0f;
		Physics.Body.LinearVelocity = Halfling.Geometry.Vector2.Zero;
		Physics.Body.AngularVelocity = 0f;
		Thrusters.ZeroActivationLevels();
		Sim.Ships.RefreshShipPosition(this);
		MoveCommand cmd = new MoveCommand(this, Commands.AllocGlobalCommandID(assertOnSceneThread: false), DetWorldCenter, DetRotation, CollisionAvoidanceFlags.None, isTentative: false);
		Commands.EnqueueCommand(cmd, append: false, confirmed: true);
		if (Sim.Camera.ViewController.FrameOfReference is AutoTrackingFrameOfReference atf)
		{
			atf.OnShipTeleported(this);
		}
		return true;
	}

	/// <summary>
	/// Draws a movement ghost at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Halfling.Geometry.Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		Renderer.DrawShipGhost(worldCenter, worldRot, color);
	}

	/// <summary>
	/// Creates a new ship by copying its parts from the specified prototype's blueprints.
	/// </summary>
	public static Ship CloneFromBlueprints(Ship prototype, int playerIndex = 0, bool cloneAesthetics = true, bool blueprintsOnly = false, bool spawnCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null)
	{
		if (prototype == null)
		{
			throw new ArgumentNullException("prototype");
		}
		Ship newShip = new Ship(prototype.Rules, prototype.Metadata.PlainShipName, playerIndex, randSeed);
		newShip.Roles.CopyRolesFrom(prototype.Roles);
		newShip.Metadata.Author = prototype.Metadata.Author;
		newShip.Metadata.Description = prototype.Metadata.Description;
		newShip.Metadata.CopyPartMetadataFrom(prototype.Metadata);
		if (cloneAesthetics)
		{
			for (int layer = 0; layer < newShip.DecalLayers.Length; layer++)
			{
				newShip.DecalLayers[layer].CopyDecalsFrom(prototype.DecalLayers[layer]);
			}
			newShip.Metadata.CopyAestheticsFrom(prototype.Metadata);
		}
		newShip.BlueprintPartNetworks.BeginBatchOperation();
		foreach (BlueprintPart blueprintPart in prototype.BlueprintParts)
		{
			newShip.BlueprintParts.CreateBlueprintPart(blueprintPart.Rules, blueprintPart.Location, blueprintPart.Rotation, blueprintPart.FlipX);
		}
		foreach (BlueprintDoor blueprintDoor in prototype.BlueprintDoors)
		{
			newShip.BlueprintDoors.CreateBlueprintDoor(blueprintDoor.Rules, blueprintDoor.Location);
		}
		newShip.Metadata.CullPartMetadata();
		newShip.BlueprintPartNetworks.EndBatchOperation();
		if (!blueprintsOnly)
		{
			newShip.MatchPhysicalToBlueprints(spawnCrew, builtByPlayer);
		}
		if (initializeToMax)
		{
			newShip.InitializeToMax();
		}
		newShip.Weapons.InstantAimAtTargets();
		return newShip;
	}

	/// <summary>
	/// Creates a new ship with no parts but otherwise identical to the specified ship including location and place in scene graph.
	/// </summary>
	public static Ship CloneEmptyFrom(Ship cloneFrom, ulong? randSeed = null)
	{
		Ship ship = new Ship(cloneFrom.Rules, cloneFrom.Metadata.PlainShipName, cloneFrom.Metadata.PlayerIndex, randSeed);
		ship.Location = cloneFrom.DetLocation;
		ship.Rotation = cloneFrom.DetRotation;
		ship.IsSelfDestructing = cloneFrom.IsSelfDestructing;
		return ship;
	}

	/// <summary>
	/// Creates a new ship that is an exact clone of the specified ship.
	/// </summary>
	/// <param name="playerIndex">If not null, the new player index for the new ship. If null, the player index will be copied from the existing ship.</param>
	/// <param name="randSeed">If not null, the new random seed for the new ship. If null, the ship's RNG will keep the state of the existing ship.</param>
	public static Ship CloneExactFrom(Ship existing, int? playerIndex = null, ulong? randSeed = null)
	{
		if (existing == null)
		{
			throw new ArgumentNullException("existing");
		}
		OBNode node = new OBNode();
		App.ObjectBitsSerializer.Write(node, existing);
		Ship newShip = App.ObjectBitsSerializer.Read<Ship>(node);
		if (playerIndex.HasValue)
		{
			int index = playerIndex.GetValueOrDefault();
			newShip.Metadata.PlayerIndex = index;
		}
		if (randSeed.HasValue)
		{
			ulong seed = randSeed.GetValueOrDefault();
			newShip.Rand.Reseed(seed);
		}
		return newShip;
	}

	/// <summary>
	/// Loads a ship-compatible Stream from the specified TextureData object.
	/// </summary>
	public static Stream LoadStream(TextureData data)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		return new TextureDataStream(data, setZeroLength: false, 1, 1, 1);
	}

	/// <summary>
	/// Loads a ship-compatible Stream from the specified file.
	/// </summary>
	public static Stream LoadStream(string filepath)
	{
		TextureData td = TextureData.LoadFrom(filepath);
		return LoadStream(td);
	}

	/// <summary>
	/// Loads a ship-compatible byte array from the specified file.
	/// </summary>
	public static byte[] LoadBytes(string filepath)
	{
		using Stream stream = LoadStream(filepath);
		using MemoryStream ms = new MemoryStream((int)stream.Length);
		stream.CopyTo(ms);
		return ms.ToArray();
	}

	/// <summary>
	/// Loads a ship-compatible OBNode from the specified TextureData object.
	/// </summary>
	public static OBNode LoadOBNode(TextureData data)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		using Stream stream = LoadStream(data);
		return LoadOBNode(stream);
	}

	/// <summary>
	/// Loads a ship-compatible OBNode from the specified Stream.
	/// </summary>
	public static OBNode LoadOBNode(Stream stream)
	{
		OBNode node;
		if (stream.CheckHeader(SAVE_FILE_HEADER))
		{
			using MemoryStream decompressed = stream.DecompressGzip();
			node = new OBNode(decompressed);
		}
		else
		{
			using MemoryStream decompressed2 = stream.DecompressGzip();
			OTFile tf = new OTFile(decompressed2);
			node = SavedShipUpgrader.ConvertFromObjectText(tf);
		}
		SavedShipUpgrader.Upgrade(node);
		return node;
	}

	/// <summary>
	/// Creates a new ship loaded from the specified node.
	/// </summary>
	public static Ship Load(OBNode node, string? shipName, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (string.IsNullOrEmpty(shipName))
		{
			shipName = ((!node.ContainsChild("Name")) ? Strings.GetText("Misc/DefaultShipName") : TextUtils.SanitizeShipName(App.ObjectBitsSerializer.ReadFromPath<string>(node, "Name")));
		}
		ShipRules rules = (node.ContainsChild("ShipRulesID") ? GameApp.Rules.GetShipRules(App.ObjectBitsSerializer.Read<ID<ShipRules>>(node["ShipRulesID"])) : GameApp.Rules.Ships[0]);
		Ship ship = new Ship(rules, shipName, playerIndex, randSeed, createDefaultRole: false, id);
		ship.Metadata.Author = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Author", "");
		ship.Metadata.Description = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Description", "");
		if (node.ContainsChild("Roles"))
		{
			ship.Roles.ReadFrom(App.ObjectBitsSerializer.GetGenericReaderForPath(node, "Roles"));
		}
		if (ship.Roles.Count == 0)
		{
			ship.Roles.AddDefaultExistingShipRole();
		}
		if (node.ContainsChild("RoofBaseColor"))
		{
			ship.Metadata.RoofBaseColor = App.ObjectBitsSerializer.Read<Color>(node["RoofBaseColor"]);
		}
		ship.Metadata.RoofBaseTexture = rules.Roofs.ReadRoofTexture(App.ObjectBitsSerializer.CreateGenericSerialReader(node), "RoofBaseTexture");
		for (int layer = 0; layer < ship.Metadata.RoofDecalColors.Length; layer++)
		{
			string name = $"RoofDecalColor{layer + 1}";
			if (node.ContainsChild(name))
			{
				ship.Metadata.RoofDecalColors[layer] = App.ObjectBitsSerializer.Read<Color>(node[name]);
			}
			else if (layer < ship.Rules.Roofs.DefaultDecalsColors.Length)
			{
				ship.Metadata.RoofDecalColors[layer] = ship.Rules.Roofs.DefaultDecalsColors[layer];
			}
			else
			{
				ship.Metadata.RoofDecalColors[layer] = Color.White;
			}
		}
		if (node.ContainsChild("FlightDirection"))
		{
			ship.Metadata.FlightDirection = new MPValue<ShipFlightDirection>(App.ObjectBitsSerializer.Read<ShipFlightDirection>(node["FlightDirection"]));
		}
		if (node.ContainsChild("BuildMirrorEnabled"))
		{
			ship.Metadata.BuildMirrorEnabled = App.ObjectBitsSerializer.Read<bool>(node["BuildMirrorEnabled"]);
		}
		if (node.ContainsChild("BuildMirrorAxis"))
		{
			ship.Metadata.BuildMirrorAxis = App.ObjectBitsSerializer.Read<MirrorAxis>(node["BuildMirrorAxis"]);
		}
		if (node.ContainsChild("BuildCenterlineX"))
		{
			ship.Metadata.BuildCenterlineX = App.ObjectBitsSerializer.Read<Range<int>?>(node["BuildCenterlineX"]);
		}
		if (node.ContainsChild("BuildCenterlineY"))
		{
			ship.Metadata.BuildCenterlineY = App.ObjectBitsSerializer.Read<Range<int>?>(node["BuildCenterlineY"]);
		}
		if (node.ContainsChild("BuildCenterlineNESW"))
		{
			ship.Metadata.BuildCenterlineNESW = App.ObjectBitsSerializer.Read<Range<int>?>(node["BuildCenterlineNESW"]);
		}
		if (node.ContainsChild("BuildCenterlineNWSE"))
		{
			ship.Metadata.BuildCenterlineNWSE = App.ObjectBitsSerializer.Read<Range<int>?>(node["BuildCenterlineNWSE"]);
		}
		if (node.ContainsChild("PaintMirrorEnabled"))
		{
			ship.Metadata.PaintMirrorEnabled = App.ObjectBitsSerializer.Read<bool>(node["PaintMirrorEnabled"]);
		}
		if (node.ContainsChild("PaintMirrorAxis"))
		{
			ship.Metadata.PaintMirrorAxis = App.ObjectBitsSerializer.Read<MirrorAxis>(node["PaintMirrorAxis"]);
		}
		if (node.ContainsChild("PaintCenterlineX"))
		{
			ship.Metadata.PaintCenterlineX = App.ObjectBitsSerializer.Read<Range<int>?>(node["PaintCenterlineX"]);
		}
		if (node.ContainsChild("PaintCenterlineY"))
		{
			ship.Metadata.PaintCenterlineY = App.ObjectBitsSerializer.Read<Range<int>?>(node["PaintCenterlineY"]);
		}
		if (node.ContainsChild("PaintCenterlineNESW"))
		{
			ship.Metadata.PaintCenterlineNESW = App.ObjectBitsSerializer.Read<Range<int>?>(node["PaintCenterlineNESW"]);
		}
		if (node.ContainsChild("PaintCenterlineNWSE"))
		{
			ship.Metadata.PaintCenterlineNWSE = App.ObjectBitsSerializer.Read<Range<int>?>(node["PaintCenterlineNWSE"]);
		}
		if (node.ContainsChild("DefaultAttackRadius"))
		{
			ship.Metadata.DefaultAttackRadius = new MPValue<float?>(App.ObjectBitsSerializer.Read<float?>(node["DefaultAttackRadius"]));
		}
		if (node.ContainsChild("DefaultAttackRotation"))
		{
			ship.Metadata.DefaultAttackRotation = new MPValue<Direction?>(App.ObjectBitsSerializer.Read<Direction?>(node["DefaultAttackRotation"]));
		}
		if (node.ContainsChild("DefaultAttackFollowAngle"))
		{
			ship.Metadata.DefaultAttackFollowAngle = new MPValue<Direction?>(App.ObjectBitsSerializer.Read<Direction?>(node["DefaultAttackFollowAngle"]));
		}
		if (node.ContainsChild("FormationOrder"))
		{
			ship.Metadata.FormationOrder = App.ObjectBitsSerializer.Read<int>(node["FormationOrder"]);
		}
		int value;
		if (node.ContainsChild("PartUIToggleStates"))
		{
			Dictionary<(PartSaveData, ID<PartToggleGuiRules>), int> partUIToggleStates = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartToggleGuiRules>), int>>(node["PartUIToggleStates"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartToggleGuiRules>), int> item in partUIToggleStates)
			{
				item.Deconstruct(out var key, out value);
				(PartSaveData, ID<PartToggleGuiRules>) tuple = key;
				PartSaveData tempPsd = tuple.Item1;
				ID<PartToggleGuiRules> toggleID = tuple.Item2;
				int state = value;
				PartSaveData psd = tempPsd;
				if (ship.Rules.TryUpgradePartSaveData(ref psd, toggleID, partUIToggleStates.Keys))
				{
					ship.Metadata.PartUIToggleStates.Set((psd, toggleID), state);
				}
			}
		}
		if (node.ContainsChild("PartUIColorValues"))
		{
			Dictionary<(PartSaveData, ID<PartColorGuiRules>), Color> partUIColorValues = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartColorGuiRules>), Color>>(node["PartUIColorValues"]);
			foreach (var (tuple3, color2) in partUIColorValues)
			{
				PartSaveData tempPsd2 = tuple3.Item1;
				ID<PartColorGuiRules> colorID = tuple3.Item2;
				Color value2 = color2;
				PartSaveData psd2 = tempPsd2;
				if (ship.Rules.TryUpgradePartSaveData(ref psd2, colorID, partUIColorValues.Keys))
				{
					ship.Metadata.PartUIColorValues.Set((psd2, colorID), value2);
				}
			}
		}
		PartSaveData key2;
		if (node.ContainsChild("CrewSourceRoles"))
		{
			Dictionary<PartSaveData, int> crewSourceRoles = App.ObjectBitsSerializer.Read<Dictionary<PartSaveData, int>>(node["CrewSourceRoles"]);
			foreach (KeyValuePair<PartSaveData, int> item2 in crewSourceRoles)
			{
				item2.Deconstruct(out key2, out value);
				PartSaveData tempPsd3 = key2;
				int roleID = value;
				if (ship.Roles.GetRoleByID(roleID) != null)
				{
					PartSaveData psd3 = tempPsd3;
					if (ship.Rules.TryUpgradePartSaveData(ref psd3, crewSourceRoles.Keys))
					{
						ship.Metadata.CrewSourceRoles.Add(psd3, roleID);
					}
				}
			}
		}
		List<PartSaveData> value3;
		if (node.ContainsChild("CrewSourceTargets"))
		{
			Dictionary<PartSaveData, List<PartSaveData>> crewSourceTargets = App.ObjectBitsSerializer.Read<Dictionary<PartSaveData, List<PartSaveData>>>(node["CrewSourceTargets"]);
			foreach (KeyValuePair<PartSaveData, List<PartSaveData>> item3 in crewSourceTargets)
			{
				item3.Deconstruct(out key2, out value3);
				PartSaveData tempSourcePsd = key2;
				List<PartSaveData> targetPsds = value3;
				PartSaveData sourcePsd = tempSourcePsd;
				if (!ship.Rules.TryUpgradePartSaveData(ref sourcePsd, crewSourceTargets.Keys))
				{
					continue;
				}
				foreach (PartSaveData tempTargetPsd in targetPsds)
				{
					PartSaveData targetPsd = tempTargetPsd;
					if (ship.Rules.TryUpgradePartSaveData(ref targetPsd, targetPsds))
					{
						ship.Metadata.CrewSourceTargets.Add(sourcePsd, targetPsd);
					}
				}
			}
		}
		if (node.ContainsChild("ResourceSupplierTargets"))
		{
			Dictionary<PartSaveData, List<PartSaveData>> resourceSupplierTargets = App.ObjectBitsSerializer.Read<Dictionary<PartSaveData, List<PartSaveData>>>(node["ResourceSupplierTargets"]);
			foreach (KeyValuePair<PartSaveData, List<PartSaveData>> item4 in resourceSupplierTargets)
			{
				item4.Deconstruct(out key2, out value3);
				PartSaveData tempSupplierPsd = key2;
				List<PartSaveData> targetPsds2 = value3;
				PartSaveData supplierPsd = tempSupplierPsd;
				if (!ship.Rules.TryUpgradePartSaveData(ref supplierPsd, resourceSupplierTargets.Keys))
				{
					continue;
				}
				foreach (PartSaveData tempTargetPsd2 in targetPsds2)
				{
					PartSaveData targetPsd2 = tempTargetPsd2;
					if (ship.Rules.TryUpgradePartSaveData(ref targetPsd2, targetPsds2))
					{
						ship.Metadata.ResourceSupplierTargets.Add(supplierPsd, targetPsd2);
					}
				}
			}
		}
		IntVector2 key3;
		ID<ResourceRules> value4;
		if (node.ContainsChild("NewFlexResourceGridTypes"))
		{
			Dictionary<IntVector2, ID<ResourceRules>> newFlexGridTypes = App.ObjectBitsSerializer.Read<Dictionary<IntVector2, ID<ResourceRules>>>(node["NewFlexResourceGridTypes"]);
			foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item5 in newFlexGridTypes)
			{
				item5.Deconstruct(out key3, out value4);
				IntVector2 shipCell = key3;
				ID<ResourceRules> resourceType = value4;
				if (GameApp.Rules.TryGetResourceRules(resourceType, out ResourceRules rr) && rr.IsStackable)
				{
					ship.Metadata.FlexResourceGridTypes.Add(shipCell, resourceType);
				}
			}
		}
		else if (node.ContainsChild("FlexResourceGridTypes"))
		{
			Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>> flexGridTypes = App.ObjectBitsSerializer.Read<Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>>>(node["FlexResourceGridTypes"]);
			foreach (KeyValuePair<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>> item6 in flexGridTypes)
			{
				item6.Deconstruct(out key2, out var value5);
				PartSaveData tempPsd4 = key2;
				Dictionary<IntVector2, ID<ResourceRules>> dict = value5;
				PartSaveData psd4 = tempPsd4;
				if (!ship.Rules.TryUpgradePartSaveData(ref psd4, flexGridTypes.Keys))
				{
					continue;
				}
				foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item7 in dict)
				{
					item7.Deconstruct(out key3, out value4);
					IntVector2 shipCell2 = key3;
					ID<ResourceRules> resourceType2 = value4;
					if (GameApp.Rules.TryGetResourceRules(resourceType2, out ResourceRules rr2) && rr2.IsStackable)
					{
						ship.Metadata.FlexResourceGridTypes[shipCell2] = resourceType2;
					}
				}
			}
		}
		(PartSaveData, ID<PartComponentRules>) key4;
		bool value6;
		if (node.ContainsChild("ResourceConsumptionToggles"))
		{
			Dictionary<(PartSaveData, ID<PartComponentRules>), bool> consumptionToggles = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartComponentRules>), bool>>(node["ResourceConsumptionToggles"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> item8 in consumptionToggles)
			{
				item8.Deconstruct(out key4, out value6);
				(PartSaveData, ID<PartComponentRules>) tuple4 = key4;
				PartSaveData tempPsd5 = tuple4.Item1;
				ID<PartComponentRules> toggleID2 = tuple4.Item2;
				bool on = value6;
				PartSaveData psd5 = tempPsd5;
				if (ship.Rules.TryUpgradePartSaveData(ref psd5, toggleID2, consumptionToggles.Keys))
				{
					ship.Metadata.ResourceConsumptionToggles.Add((psd5, toggleID2), on);
				}
			}
		}
		if (node.ContainsChild("ResourceSupplyToggles"))
		{
			Dictionary<(PartSaveData, ID<PartComponentRules>), bool> supplyToggles = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartComponentRules>), bool>>(node["ResourceSupplyToggles"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> item9 in supplyToggles)
			{
				item9.Deconstruct(out key4, out value6);
				(PartSaveData, ID<PartComponentRules>) tuple5 = key4;
				PartSaveData tempPsd6 = tuple5.Item1;
				ID<PartComponentRules> toggleID3 = tuple5.Item2;
				bool on2 = value6;
				PartSaveData psd6 = tempPsd6;
				if (ship.Rules.TryUpgradePartSaveData(ref psd6, toggleID3, supplyToggles.Keys))
				{
					ship.Metadata.ResourceSupplyToggles.Add((psd6, toggleID3), on2);
				}
			}
		}
		if (node.ContainsChild("WeaponSelfTargets"))
		{
			ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTargets = App.ObjectBitsSerializer.Read<ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData>>(node["WeaponSelfTargets"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), PartSaveData> item10 in weaponSelfTargets)
			{
				item10.Deconstruct(out key4, out key2);
				(PartSaveData, ID<PartComponentRules>) tuple6 = key4;
				PartSaveData tempWeaponPsd = tuple6.Item1;
				ID<PartComponentRules> componentID = tuple6.Item2;
				PartSaveData tempTargetPsd3 = key2;
				PartSaveData weaponPsd = tempWeaponPsd;
				if (ship.Rules.TryUpgradePartSaveData(ref weaponPsd, componentID, weaponSelfTargets.Keys))
				{
					PartSaveData targetPsd3 = tempTargetPsd3;
					if (ship.Rules.TryUpgradePartSaveData(ref targetPsd3, null))
					{
						ship.Metadata.WeaponSelfTargets.Add((weaponPsd, componentID), targetPsd3);
					}
				}
			}
		}
		if (node.ContainsChild("WeaponDirectControlBindings"))
		{
			Dictionary<(PartSaveData, ID<PartComponentRules>), int?> directControlBindings = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartComponentRules>), int?>>(node["WeaponDirectControlBindings"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), int?> item11 in directControlBindings)
			{
				item11.Deconstruct(out key4, out var value7);
				(PartSaveData, ID<PartComponentRules>) tuple7 = key4;
				PartSaveData tempPsd7 = tuple7.Item1;
				ID<PartComponentRules> componentID2 = tuple7.Item2;
				int? binding = value7;
				PartSaveData psd7 = tempPsd7;
				if (ship.Rules.TryUpgradePartSaveData(ref psd7, componentID2, directControlBindings.Keys))
				{
					ship.Metadata.WeaponDirectControlBindings.Add((psd7, componentID2), binding);
				}
			}
		}
		if (node.ContainsChild("CustomWeaponCoverages"))
		{
			Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverages = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>>>(node["CustomWeaponCoverages"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> item12 in customWeaponCoverages)
			{
				item12.Deconstruct(out key4, out var value8);
				(PartSaveData, ID<PartComponentRules>) tuple8 = key4;
				PartSaveData tempPsd8 = tuple8.Item1;
				ID<PartComponentRules> componentID3 = tuple8.Item2;
				MPValue<WeaponCoverage> coverage = value8;
				PartSaveData psd8 = tempPsd8;
				if (coverage.Confirmed != default(WeaponCoverage) && ship.Rules.TryUpgradePartSaveData(ref psd8, componentID3, customWeaponCoverages.Keys))
				{
					ship.Metadata.CustomWeaponCoverages.Add((psd8, componentID3), coverage);
				}
			}
		}
		if (node.ContainsChild("WeaponShipRelativeTargets"))
		{
			Dictionary<(PartSaveData, ID<PartComponentRules>), Halfling.Geometry.Vector2> weaponShipRelativeTargets = App.ObjectBitsSerializer.Read<Dictionary<(PartSaveData, ID<PartComponentRules>), Halfling.Geometry.Vector2>>(node["WeaponShipRelativeTargets"]);
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), Halfling.Geometry.Vector2> item13 in weaponShipRelativeTargets)
			{
				item13.Deconstruct(out key4, out var value9);
				(PartSaveData, ID<PartComponentRules>) tuple9 = key4;
				PartSaveData tempPsd9 = tuple9.Item1;
				ID<PartComponentRules> componentID4 = tuple9.Item2;
				Halfling.Geometry.Vector2 shipLoc = value9;
				PartSaveData psd9 = tempPsd9;
				if (ship.Rules.TryUpgradePartSaveData(ref psd9, componentID4, weaponShipRelativeTargets.Keys))
				{
					ship.Metadata.MigrateWeaponShipRelativeTarget(psd9, componentID4, shipLoc);
				}
			}
		}
		if (node.ContainsChild("PartControlGroups"))
		{
			Dictionary<int, HashSet<PartSaveData>> partControlGroups = App.ObjectBitsSerializer.Read<Dictionary<int, HashSet<PartSaveData>>>(node["PartControlGroups"]);
			foreach (KeyValuePair<int, HashSet<PartSaveData>> item14 in partControlGroups)
			{
				item14.Deconstruct(out value, out var value10);
				int group = value;
				HashSet<PartSaveData> parts = value10;
				foreach (PartSaveData tempPsd10 in parts)
				{
					PartSaveData psd10 = tempPsd10;
					if (ship.Rules.TryUpgradePartSaveData(ref psd10, parts))
					{
						if (!ship.Metadata.PartControlGroups.TryGetValue(group, out HashSet<PartSaveData> partsInGroup))
						{
							ship.Metadata.PartControlGroups.Add(group, partsInGroup = new HashSet<PartSaveData>());
						}
						partsInGroup.Add(psd10);
					}
				}
			}
		}
		if (node.ContainsChild("BannedResourceTypes"))
		{
			ship.Metadata.BannedResourceTypes = App.ObjectBitsSerializer.ReadFromPath<HashSet<ID<ResourceRules>>>(node, "BannedResourceTypes");
		}
		if (node.ContainsChild("ResourceLimits"))
		{
			ship.Metadata.ResourceLimits = App.ObjectBitsSerializer.ReadFromPath<Dictionary<ID<ResourceRules>, MPValue<int>>>(node, "ResourceLimits");
		}
		if (node.ContainsChild("ResourceDesires"))
		{
			ship.Metadata.ResourceDesires = App.ObjectBitsSerializer.ReadFromPath<Dictionary<ID<ResourceRules>, MPValue<int>>>(node, "ResourceDesires");
		}
		IntVector2 offset = IntVector2.Zero;
		if (node.ContainsChild("Parts"))
		{
			PartSaveData[] partsSaveData = App.ObjectBitsSerializer.Read<PartSaveData[]>(node["Parts"]);
			if (centerOnZero)
			{
				offset = -PartSaveData.GetCenter(rules, partsSaveData);
			}
			Array.Sort(partsSaveData, (PartSaveData partSaveData, PartSaveData partSaveData2) => partSaveData.Location.CompareTo(in partSaveData2.Location));
			ship.BlueprintParts.LoadSaveData(partsSaveData, offset);
			ship.Metadata.CullPartMetadata();
		}
		if (node.ContainsChild("Doors"))
		{
			DoorSaveData[] doorsSaveData = App.ObjectBitsSerializer.Read<DoorSaveData[]>(node["Doors"]);
			Array.Sort(doorsSaveData, (DoorSaveData d1, DoorSaveData d2) => d1.Location.CompareTo(d2.Location));
			ship.BlueprintDoors.LoadSaveData(doorsSaveData, offset);
		}
		if (!blueprintsOnly)
		{
			ship.MatchPhysicalToBlueprints(spawnWithCrew, builtByPlayer);
		}
		for (int layer2 = 0; layer2 < ship.DecalLayers.Length; layer2++)
		{
			string name2 = $"Decals{layer2 + 1}";
			if (node.ContainsChild(name2))
			{
				Decal[] decals = App.ObjectBitsSerializer.Read<Decal[]>(node[name2]);
				Array.Sort(decals, (Decal d1, Decal d2) => d1.Location.CompareTo(in d2.Location));
				ship.DecalLayers[layer2].LoadSaveData(decals, offset);
			}
		}
		if (initializeToMax)
		{
			ship.InitializeToMax();
		}
		ship.Weapons.InstantAimAtTargets();
		return ship;
	}

	/// <summary>
	/// Creates a new ship loaded from the specified byte array.
	/// </summary>
	public static Ship Load(byte[] bytes, string shipName, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (bytes == null)
		{
			throw new ArgumentNullException("bytes");
		}
		using MemoryStream stream = new MemoryStream(bytes);
		return Load(stream, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Creates a new ship loaded from the specified Stream.
	/// </summary>
	public static Ship Load(Stream stream, string shipName, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		OBNode node = LoadOBNode(stream);
		return Load(node, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Creates a new ship loaded from the specified TextureData.
	/// </summary>
	public static Ship Load(TextureData data, string? shipName, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		OBNode node = LoadOBNode(data);
		return Load(node, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Creates a new ship loaded from the specified file.
	/// </summary>
	public static Ship Load(string filepath, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		string shipName = GetNameFromFilename(filepath);
		using FileStream fs = File.OpenRead(App.Platform?.ResolveAssetPath(filepath) ?? filepath);
		if (fs.CheckHeader(SAVE_FILE_HEADER))
		{
			fs.Position = 0L;
			OBNode node = LoadOBNode(fs);
			return Load(node, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
		}
		fs.Position = 0L;
		using TextureData data = TextureData.LoadFrom(fs);
		return Load(data, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Attempts to load a new ship from the specified file.
	/// If the attempt is unsuccessful, returns null.
	/// </summary>
	/// <param name="showErrorDialog">If true and en error occurs, an error dialog will be displayed to the player.</param>
	public static Ship? TryLoad(string filepath, bool showErrorDialog, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		try
		{
			return Load(filepath, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			if (showErrorDialog)
			{
				OneButtonDialog.Show(Strings.FormatText("Misc/LoadShipError", StringTools.EscapeForXml(ex.Message)));
			}
			return null;
		}
	}

	/// <summary>
	/// Creates a new ship loaded from the specified base-64 encoded string.
	/// </summary>
	public static Ship LoadFromBase64(string base64, string shipName, int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		if (base64 == null)
		{
			throw new ArgumentNullException("base64");
		}
		byte[] bytes = Convert.FromBase64String(base64);
		using MemoryStream ms = new MemoryStream(bytes);
		OBNode obNode = new OBNode(ms);
		return Load(obNode, shipName, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Calculates the part counts from the ship data in the specified ObjectText node.
	/// </summary>
	public static void LoadMetrics(OBNode node, out ShipRules rules, out int baseCost, out int totalCost, out int techsCost, out int crew, out string author, out string description)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		rules = (node.ContainsChild("ShipRulesID") ? GameApp.Rules.GetShipRules(App.ObjectBitsSerializer.Read<ID<ShipRules>>(node["ShipRulesID"])) : GameApp.Rules.Ships[0]);
		baseCost = 0;
		totalCost = 0;
		techsCost = 0;
		crew = 0;
		TempHashSet<TechRules> techsRequired = TempHashSet<TechRules>.Alloc();
		try
		{
			Dictionary<(PartSaveData Part, ID<PartToggleGuiRules> ComponentID), int> partUIToggleStates = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "PartUIToggleStates", new Dictionary<(PartSaveData, ID<PartToggleGuiRules>), int>());
			foreach (var (toggle, mode) in partUIToggleStates)
			{
				_DoToggleChoice(new TechRules.ToggleChoice(toggle.Item2, mode));
				_DoToggleChoice(new TechRules.ToggleChoice(toggle.Item2, mode, toggle.Item1.ID));
			}
			if (node.ExistsAtPath("Parts"))
			{
				PartSaveData[] partsSaveData = App.ObjectBitsSerializer.ReadFromPath<PartSaveData[]>(node, "Parts");
				PartSaveData[] array = partsSaveData;
				for (int i = 0; i < array.Length; i++)
				{
					PartSaveData psd = array[i];
					if (rules.PartsByID.TryGetValue(psd.ID, out PartRules partRules))
					{
						baseCost += partRules.Cost;
						totalCost += partRules.Cost + partRules.GetStoredResourcesCost(_GetToggleMode);
						crew += partRules.CrewCapacity;
						if (GameApp.Rules.CareerMode.TechsByPart.TryGetValue(partRules.ID, out List<TechRules> list) && list.Count > 0 && techsRequired.All((TechRules tr) =>
						{
							HashSet<ID<PartRules>>? partsUnlocked = tr.PartsUnlocked;
							return partsUnlocked == null || !partsUnlocked.Contains(psd.ID);
						}))
						{
							_AddTech(list[0]);
						}
					}
					int? _GetToggleMode(ID<PartToggleGuiRules> toggleID)
					{
						if (partUIToggleStates.TryGetValue((psd, toggleID), out var mode2))
						{
							return mode2;
						}
						return null;
					}
				}
			}
			if (node.ExistsAtPath("Doors"))
			{
				DoorSaveData[] doorsSaveData = App.ObjectBitsSerializer.ReadFromPath<DoorSaveData[]>(node, "Doors");
				DoorSaveData[] array2 = doorsSaveData;
				for (int num2 = 0; num2 < array2.Length; num2++)
				{
					DoorSaveData dsd = array2[num2];
					ID<DoorRules> id = dsd.ID ?? rules.DefaultDoorID;
					if (rules.DoorsByID.TryGetValue(id, out DoorRules doorRules))
					{
						baseCost += doorRules.Cost;
						totalCost += doorRules.Cost;
						if (GameApp.Rules.CareerMode.TechsByDoor.TryGetValue(doorRules.ID, out List<TechRules> list2) && list2.Count > 0 && techsRequired.All((TechRules tr) =>
						{
							HashSet<ID<DoorRules>>? doorsUnlocked = tr.DoorsUnlocked;
							return doorsUnlocked == null || !doorsUnlocked.Contains(id);
						}))
						{
							_AddTech(list2[0]);
						}
					}
				}
			}
			techsCost += techsRequired.Sum((TechRules t) => t.Cost);
			IntVector2 key;
			ID<ResourceRules> value;
			if (node.ContainsChild("NewFlexResourceGridTypes"))
			{
				Dictionary<IntVector2, ID<ResourceRules>> newFlexGridTypes = App.ObjectBitsSerializer.Read<Dictionary<IntVector2, ID<ResourceRules>>>(node["NewFlexResourceGridTypes"]);
				foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item in newFlexGridTypes)
				{
					item.Deconstruct(out key, out value);
					ID<ResourceRules> resourceType = value;
					if (GameApp.Rules.TryGetResourceRules(resourceType, out ResourceRules rr) && rr.IsStackable)
					{
						totalCost += rr.StackCost;
					}
				}
			}
			else if (node.ExistsAtPath("FlexResourceGridTypes"))
			{
				Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>> flexGridTypes = App.ObjectBitsSerializer.ReadFromPath<Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>>>(node, "FlexResourceGridTypes");
				foreach (var (_, dict) in flexGridTypes)
				{
					foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item2 in dict)
					{
						item2.Deconstruct(out key, out value);
						ID<ResourceRules> resourceType2 = value;
						if (GameApp.Rules.TryGetResourceRules(resourceType2, out ResourceRules rr2) && rr2.IsStackable)
						{
							totalCost += rr2.StackCost;
						}
					}
				}
			}
			totalCost += crew * GameApp.Rules.Crew.CostPerCrew;
			author = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Author", "");
			description = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Description", "");
			description = description.Substring(0, Mathx.Min(1000, description.Length));
		}
		finally
		{
			if (techsRequired != null)
			{
				((IDisposable)techsRequired).Dispose();
			}
		}
		void _AddTech(TechRules tech)
		{
			if (techsRequired.Add(tech) && tech.Prerequisites != null)
			{
				foreach (ID<TechRules> prereq in tech.Prerequisites)
				{
					if (GameApp.Rules.CareerMode.TechsByID.TryGetValue(prereq, out TechRules tr))
					{
						_AddTech(tr);
					}
				}
			}
		}
		void _DoToggleChoice(TechRules.ToggleChoice toggleChoice)
		{
			if (GameApp.Rules.CareerMode.TechsByToggleChoice.TryGetValue(toggleChoice, out List<TechRules> list3) && list3.Count > 0 && techsRequired.All((TechRules tr) =>
			{
				HashSet<TechRules.ToggleChoice>? toggleChoicesUnlocked = tr.ToggleChoicesUnlocked;
				return toggleChoicesUnlocked == null || !toggleChoicesUnlocked.Contains(toggleChoice);
			}))
			{
				_AddTech(list3[0]);
			}
		}
	}

	/// <summary>
	/// Calculates the part counts from the ship data in the specified TextureData.
	/// </summary>
	public static void LoadMetrics(TextureData data, out ShipRules rules, out int baseCost, out int totalCost, out int techsCost, out int crew, out string author, out string description)
	{
		OBNode node = LoadOBNode(data);
		LoadMetrics(node, out rules, out baseCost, out totalCost, out techsCost, out crew, out author, out description);
	}

	/// <summary>
	/// Calculates the part counts from the ship data in the specified steam.
	/// </summary>
	public static void LoadMetrics(Stream stream, out ShipRules rules, out int baseCost, out int totalCost, out int techsCost, out int crew, out string author, out string description)
	{
		OBNode node = LoadOBNode(stream);
		LoadMetrics(node, out rules, out baseCost, out totalCost, out techsCost, out crew, out author, out description);
	}

	/// <summary>
	/// Calculates the part counts from the ship data in the specified file.
	/// </summary>
	public static void LoadMetrics(string filepath, out ShipRules rules, out int baseCost, out int totalCost, out int techsCost, out int crew, out string author, out string description)
	{
		using TextureData data = TextureData.LoadFrom(filepath);
		LoadMetrics(data, out rules, out baseCost, out totalCost, out techsCost, out crew, out author, out description);
	}

	/// <summary>
	/// Returns the ship name given the specified filename.
	/// </summary>
	public static string? GetNameFromFilename(string filename)
	{
		filename = Path.GetFileName(filename);
		if (filename.EndsWith(".ship.png", StringComparison.OrdinalIgnoreCase))
		{
			return TextUtils.SanitizeShipName(filename.Substring(0, filename.Length - ".ship.png".Length));
		}
		return null;
	}

	/// <summary>
	/// Fixes the specified ship url to be one that can actually be handled.
	/// </summary>
	public static string FixShipDownloadURL(string url)
	{
		return url.Replace("format=webp", "format=png");
	}

	/// <summary>
	/// Returns the cell underneath the specified ship-relative location.
	/// </summary>
	public static IntVector2 GetCellFromShipLoc(Halfling.Geometry.Vector2 loc)
	{
		return new IntVector2((int)Mathx.Floor(loc.X), (int)Mathx.Floor(loc.Y));
	}

	/// <summary>
	/// Flips the specified cell across the vertical centerline of the ship.
	/// </summary>
	public static IntVector2 MirrorCellX(IntVector2 cell, Range<int> shipBounds)
	{
		cell.X = shipBounds.Min + (shipBounds.Max - cell.X) - 1;
		return cell;
	}

	/// <summary>
	/// Flips the specified cell across the horizontal centerline of the ship.
	/// </summary>
	public static IntVector2 MirrorCellY(IntVector2 cell, Range<int> shipBounds)
	{
		cell.Y = shipBounds.Min + (shipBounds.Max - cell.Y) - 1;
		return cell;
	}

	/// <summary>
	/// Flips the specified cell across the diagonal NE/SW centerline of the ship.
	/// </summary>
	public static IntVector2 MirrorCellNESW(IntVector2 cell, Range<int> shipBounds)
	{
		IntVector2 ret = default;
		ret.X = shipBounds.Min + (shipBounds.Max - cell.Y) - 1;
		ret.Y = shipBounds.Min + (shipBounds.Max - cell.X) - 1;
		return ret;
	}

	/// <summary>
	/// Flips the specified cell across the diagonal NW/SE centerline of the ship.
	/// </summary>
	public static IntVector2 MirrorCellNWSE(IntVector2 cell, Range<int> shipBounds)
	{
		IntVector2 ret = default;
		ret.X = cell.Y - shipBounds.Min - shipBounds.Max;
		ret.Y = shipBounds.Max + cell.X + shipBounds.Min;
		return ret;
	}

	/// <summary>
	/// Flips the specified point across the vertical centerline of the ship.
	/// </summary>
	public static Halfling.Geometry.Vector2 MirrorPointX(Halfling.Geometry.Vector2 point, Range<int> shipBounds)
	{
		point.X = (float)shipBounds.Min + ((float)shipBounds.Max - point.X);
		return point;
	}

	/// <summary>
	/// Flips the specified point across the horizontal centerline of the ship.
	/// </summary>
	public static Halfling.Geometry.Vector2 MirrorPointY(Halfling.Geometry.Vector2 point, Range<int> shipBounds)
	{
		point.Y = (float)shipBounds.Min + ((float)shipBounds.Max - point.Y);
		return point;
	}

	/// <summary>
	/// Flips the specified point across the diagonal NE/SW centerline of the ship.
	/// </summary>
	public static Halfling.Geometry.Vector2 MirrorPointNESW(Halfling.Geometry.Vector2 point, Range<int> shipBounds)
	{
		return new Halfling.Geometry.Vector2((float)shipBounds.Min + ((float)shipBounds.Max - point.Y), (float)shipBounds.Min + ((float)shipBounds.Max - point.X));
	}

	/// <summary>
	/// Flips the specified point across the diagonal NW/SE centerline of the ship.
	/// </summary>
	public static Halfling.Geometry.Vector2 MirrorPointNWSE(Halfling.Geometry.Vector2 point, Range<int> shipBounds)
	{
		return new Halfling.Geometry.Vector2(point.Y - (float)shipBounds.Min - (float)shipBounds.Max, (float)shipBounds.Max + point.X + (float)shipBounds.Min);
	}

	/// <summary>
	/// Mirrors an axis of the specified rect across the vertical centerline of the ship.
	/// </summary>
	public static IntRect MirrorRectX(IntRect rect, Range<int> shipBounds)
	{
		rect.X = shipBounds.Min + (shipBounds.Max - rect.X) - rect.Width;
		return rect;
	}

	/// <summary>
	/// Mirrors an axis of the specified rect across the horizontal centerline of the ship.
	/// </summary>
	public static IntRect MirrorRectY(IntRect rect, Range<int> shipBounds)
	{
		rect.Y = shipBounds.Min + (shipBounds.Max - rect.Y) - rect.Height;
		return rect;
	}

	/// <summary>
	/// Mirrors the specified rect across the diagonal NE/SW centerline of the ship.
	/// </summary>
	public static IntRect MirrorRectNESW(IntRect rect, Range<int> shipBounds)
	{
		return new IntRect(shipBounds.Min + (shipBounds.Max - rect.Y) - rect.Height, shipBounds.Min + (shipBounds.Max - rect.X) - rect.Width, rect.Height, rect.Width);
	}

	/// <summary>
	/// Mirrors tje specified rect across the diagonal NW/SE centerline of the ship.
	/// </summary>
	public static IntRect MirrorRectNWSE(IntRect rect, Range<int> shipBounds)
	{
		return new IntRect(rect.Y - shipBounds.Min - shipBounds.Max, shipBounds.Max + rect.X + shipBounds.Min, rect.Height, rect.Width);
	}

	/// <summary>
	/// Called by the constructor to load the ship rules.
	/// </summary>
	private static ShipRules LoadRules(GenericSerialReader reader)
	{
		ID<ShipRules> shipID = reader.ReadFromPath<ID<ShipRules>>("RulesID");
		if (!GameApp.Rules.TryGetShipRules(shipID, out ShipRules rules))
		{
			throw new DeserializeAsNullException();
		}
		return rules;
	}

	/// <summary>
	/// Called when this SimObject has been added to the SimRoot.
	/// </summary>
	protected override void OnAddedToSim()
	{
		if (_needsBlueprintValidityCheck)
		{
			SetNeedsBlueprintValidityUpdate(forceEnqueue: true);
		}
	}

	Halfling.Geometry.Vector2 IFrameOfReference.TransformPointToWorld(Halfling.Geometry.Vector2 point)
	{
		return TransformPointToWorld(point);
	}

	Halfling.Geometry.Vector2 IFrameOfReference.TransformPointFromWorld(Halfling.Geometry.Vector2 point)
	{
		return TransformPointFromWorld(point);
	}

	Halfling.Geometry.Vector2 IFrameOfReference.TransformOffsetToWorld(Halfling.Geometry.Vector2 offset)
	{
		return TransformOffsetToWorld(offset);
	}

	Halfling.Geometry.Vector2 IFrameOfReference.TransformOffsetFromWorld(Halfling.Geometry.Vector2 offset)
	{
		return TransformOffsetFromWorld(offset);
	}

	T IFrameOfReference.TransformShapeToWorld<T>(T shape)
	{
		return TransformShapeToWorld(shape);
	}

	T IFrameOfReference.TransformShapeFromWorld<T>(T shape)
	{
		return TransformShapeFromWorld(shape);
	}

	float IFrameOfReference.TransformScaleToWorld(float scale)
	{
		return TransformScaleToWorld(scale);
	}

	float IFrameOfReference.TransformScaleFromWorld(float scale)
	{
		return TransformScaleFromWorld(scale);
	}
}
