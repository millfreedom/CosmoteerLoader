using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Nebulas;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// The base class for PvP sim modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PvpSimModeManager : SimModeManager
{
	private CircleRenderer? _perimeterRenderer;

	/// <summary>
	/// Gets the radius percent for the perimeter circle
	/// </summary>
	protected Interpolated<float> _circleRadiusFactor;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public PvpModeRules Rules => GetPvpModeRules();

	/// <summary>
	/// Gets the GameRoot that contains this PvpSimModeManager.
	/// </summary>
	public new GameRoot Game => base.Game;

	/// <summary>
	/// Gets the PvpGameModeManager for the current game.
	/// </summary>
	public PvpGameModeManager GameMode => (PvpGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public PvpInit Init => GameMode.Init;

	/// <summary>
	/// Gets the perimeter outside of which ships will take damage.
	/// This is the initial radius of the perimeter, which may shrink over time.
	/// </summary>
	[Serialize]
	public Circle? InitialPerimeter { get; protected set; }

	/// <summary>
	/// Gets the amount of time remaining in the match, or null if there is no time limit.
	/// </summary>
	public override Time? TimeRemaining
	{
		get
		{
			if (Init.TimeLimit <= Time.Zero)
			{
				return null;
			}
			return Mathx.Max(Init.TotalTime - Sim.LogicalTime, 0f);
		}
	}

	/// <summary>
	/// Creates a new PvpSimModeManager for the specified SimRoot.
	/// </summary>
	protected PvpSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Creates a new PvpSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PvpSimModeManager(GenericSerialReader reader)
		: base(SerialState.CurrentOperation.GetCustomObject<SimRoot>())
	{
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject((SimModeManager?)this);
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this sim mode.
	/// </summary>
	public override void Dispose()
	{
		_perimeterRenderer?.Dispose();
		_perimeterRenderer = null;
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		Sim.ClockScale = new MPValue<float>(Init.GameSpeed);
		Sim.Clock.ScaleFactor = Init.GameSpeed;
		List<Ship> ships = new List<Ship>();
		for (int playerIndex = 0; playerIndex < Init.MPPlayers.Count; playerIndex++)
		{
			if (!Init.MPPlayers[playerIndex].IsObserver)
			{
				SpawnPlayer(playerIndex, setControlGroups: true, addToSim: false, ships);
			}
		}
		PositionStartingShips(ships);
		foreach (Ship ship in ships)
		{
			Sim.Ships.Add(ship, giveDefaultCommand: true);
		}
		if (Init.PerimeterDistance > 0f)
		{
			float radius = 0f;
			foreach (Circle c in GetPerimeterDistanceObjects())
			{
				radius = Mathx.Max(c.Center.DistanceTo(in Circle.Zero) + c.Radius, radius);
			}
			radius += Init.PerimeterDistance;
			InitialPerimeter = new Circle(in Vector2.Zero, radius);
		}
		Dictionary<ID<SimObjectSpawner>, List<Circle>> extraTagLocs = new Dictionary<ID<SimObjectSpawner>, List<Circle>>();
		List<Circle> shipTagsList = new List<Circle>();
		extraTagLocs.Add(new ID<SimObjectSpawner>("player"), shipTagsList);
		foreach (Ship ship2 in ships)
		{
			shipTagsList.Add(ship2.DetWorldBoundingCircle);
		}
		GetExtraTagLocs(extraTagLocs);
		SimulationGenerator generator = Rules.AsteroidDensities[Init.AsteroidDensityIndex].Generator;
		SimRoot sim = Sim;
		FastRand rand = Sim.Rand;
		float areaRadius = InitialPerimeter?.Radius ?? 0f;
		Dictionary<ID<SimObjectSpawner>, List<Circle>> extraTagLocs2 = extraTagLocs;
		generator.Generate(sim, rand, loadInstantly: true, default, areaRadius, addExistingSpawnTags: false, extraTagLocs2);
		SimulationGenerator generator2 = Rules.NebulasTypes[Init.NebulasTypeIndex].Generator;
		SimRoot sim2 = Sim;
		FastRand rand2 = Sim.Rand;
		areaRadius = InitialPerimeter?.Radius ?? 0f;
		extraTagLocs2 = extraTagLocs;
		generator2.Generate(sim2, rand2, loadInstantly: true, default, areaRadius, addExistingSpawnTags: false, extraTagLocs2);
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public override void OnSimStarting(bool loaded)
	{
		Sim.AddOneTimePreInputCallback(delegate
		{
			if (InitialPerimeter.HasValue)
			{
				_perimeterRenderer = new CircleRenderer(Rules.PerimeterCircle);
				_perimeterRenderer.InnerRadius = InitialPerimeter.Value.Radius;
				Rect uVRect = _perimeterRenderer.UVRect;
				uVRect.Width = Mathx.Ceiling(uVRect.Width * 2f * (float)Math.PI * InitialPerimeter.Value.Radius / _perimeterRenderer.Thickness);
				_perimeterRenderer.UVRect = uVRect;
				Sim.Overlays.DrawingCustomOverlays += OnDrawPerimeter;
			}
			if (!loaded)
			{
				InitializeCamera();
			}
		});
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can attack the ships of 'targetPlayer'.
	/// </summary>
	public override bool CanAttack(int sourcePlayer, int targetPlayer)
	{
		if (sourcePlayer != targetPlayer)
		{
			return CanDamage(sourcePlayer, targetPlayer, HealthType.Operational, isExplicitlyTargeted: false, isSameShip: false);
		}
		return true;
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can damage the ships of 'targetPlayer'.
	/// </summary>
	/// <param name="healthType">The type of health being damaged, or null if unknown to use the most permissive type of health.</param>
	/// <param name="isExplicitlyTargeted">True if the player has explicitly targeted the target.</param>
	/// <param name="isSameShip">True if the ship is potentially damaging itself.</param>
	public override bool CanDamage(int sourcePlayer, int targetPlayer, HealthType? healthType, bool isExplicitlyTargeted, bool isSameShip)
	{
		if (!Init.FriendlyFire || healthType == HealthType.Structural)
		{
			return base.CanDamage(sourcePlayer, targetPlayer, healthType, isExplicitlyTargeted, isSameShip);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited sight.
	/// </summary>
	public override bool TeamHasUnlimitedSightRange(int team)
	{
		if (Init.FogOfWar)
		{
			return base.TeamHasUnlimitedSightRange(team);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified team can hidden objects.
	/// </summary>
	public override bool TeamSeesHiddenObjects(int team)
	{
		if (!GameMode.IsBattleEnded && team != -5)
		{
			return GameMode.IsTeamDefeated(team);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited radar.
	/// </summary>
	public override bool TeamHasUnlimitedRadar(int team)
	{
		return true;
	}

	/// <summary>
	/// Returns the amount of money that will be refunded when selling a ship or part of the specified cost.
	/// </summary>
	public override int GetSaleRefund(IRefundable ware, bool isPlayer)
	{
		return (int)((float)ware.Cost * Rules.ShipSaleRefund);
	}

	/// <summary>
	/// Returns whether, for the purposes of this game mode, the specified ship is significant.
	/// </summary>
	public override bool IsShipSignificant(Ship ship)
	{
		bool? flag = ship.SpecialSignificanceProvider?.IsSignificant;
		if (!flag.HasValue)
		{
			if (ship.Metadata.PlayerIndex >= 0)
			{
				return ship.Commands.HasSignificantCommandParts;
			}
			return false;
		}
		return flag == true;
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public override int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		updateCrewAllegiance = null;
		if (ship.Crew.Assigned.Count == 0 || (!ship.Commands.HasSignificantCommandParts && !_HasSignificantWeapons()))
		{
			return -3;
		}
		return ship.Metadata.PlayerIndex;
		bool _HasSignificantWeapons()
		{
			return ship.Weapons.Any((Weapon w) => w.Part.IsSignificant && !w.Rules.IsDefensiveOnly);
		}
	}

	/// <summary>
	/// Returns the chance (between 0 and 1) that a resource nugget should be dropped.
	/// </summary>
	public override float GetNuggetDropChance(ResourceRules rr, NuggetDropSource dropSource, float salvageFraction, bool isPlayer, Ship? sourceShip)
	{
		if (Init.ResourceDrops)
		{
			return base.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer, sourceShip);
		}
		if (Init.ShipConstruction)
		{
			return Mathx.Lerp(0f, base.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer, sourceShip), salvageFraction);
		}
		return 0f;
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic at a fixed rate after the simulation updates.
	/// </summary>
	public override void FixedUpdate()
	{
		UpdatePerimeterCircle();
		if (!InitialPerimeter.HasValue)
		{
			return;
		}
		Circle curPerimeter = GetPerimeterCircle(deterministic: true);
		foreach (Ship ship in Sim.Ships)
		{
			if (!ship.Rules.ImmuneToEnvDamage && !curPerimeter.Contains(ship.DetWorldBoundingCircle))
			{
				float distToPerimeter = ship.DetWorldCenter.DistanceTo(in curPerimeter);
				float damageFraction = Rules.PerimeterDamageFractionPerTick + Rules.PerimeterDamageFractionPerTickPerDistance * distToPerimeter;
				using (Sim.PushCurrentActionSourcePlayer(ship.Metadata.PlayerIndex))
				{
					ship.ApplyContinuousDamage(Rules.PerimeterDamageChancePerTick, damageFraction, Rules.PerimeterDamageMediaEffects, _PartFilter);
				}
			}
		}
		using (TempList<SpaceCrew> crewToDamage = TempList<SpaceCrew>.Alloc())
		{
			foreach (SpaceCrew sc in Sim.Crew.InSpace)
			{
				if (!curPerimeter.Contains(sc.DetWorldLocation))
				{
					crewToDamage.Add(sc);
				}
			}
			foreach (SpaceCrew sc2 in crewToDamage)
			{
				float distToPerimeter2 = sc2.DetWorldLocation.DistanceTo(in curPerimeter);
				int damage = (int)Mathx.Ceiling(Rules.PerimeterCrewDamagePerTick + Rules.PerimeterCrewDamagePerTickPerDistance * distToPerimeter2);
				if (damage > 0)
				{
					sc2.OnHit(damage);
				}
			}
		}
		bool _PartFilter(Part part)
		{
			Vector2 partCenter = part.Ship.DetTransformShapeToWorld(part.LocalPhysicalCenter);
			return !curPerimeter.Contains(in partCenter);
		}
	}

	/// <summary>
	/// Updates the shrinking perimeter circle.
	/// </summary>
	public virtual void UpdatePerimeterCircle()
	{
		if (Init.ShrinkingPerimeter && TimeRemaining.HasValue)
		{
			_circleRadiusFactor.Update(TimeRemaining.Value / Init.TotalTime);
		}
	}

	/// <summary>
	/// Possibly modifies the specified destination location to prevent the ship from accidentally entering dangerous territory.
	/// </summary>
	public override void ClampAIDestination(Ship? ship, ref Vector2 avoidanceLoc)
	{
		if (InitialPerimeter.HasValue)
		{
			Circle perimeter = GetPerimeterCircle(deterministic: true);
			float shipRadius = ship?.WorldBoundingRadius ?? 0f;
			perimeter.Radius = Mathx.Max(perimeter.Radius - shipRadius * 2f, 0f);
			avoidanceLoc = perimeter.ClampPoint(in avoidanceLoc);
		}
	}

	/// <summary>
	/// Returns whether the A.I. can attack the specified ship.
	/// </summary>
	public override bool AllowAIToAttack(Ship sourceShip, Ship targetShip)
	{
		if (InitialPerimeter.HasValue)
		{
			return GetPerimeterCircle(deterministic: true).IntersectsWith(targetShip.DetWorldBoundingCircle);
		}
		return true;
	}

	/// <summary>
	/// Returns any mode-specific world-space rectangles that should be visible in the minimap.
	/// </summary>
	public override IEnumerable<RotRect> GetMinimapViewRects(Direction minimapRot)
	{
		if (InitialPerimeter.HasValue)
		{
			yield return GetPerimeterCircle(deterministic: false).BoundingRect.RotateAroundCenter(minimapRot);
		}
	}

	/// <summary>
	/// Draws any mode-specific game objects onto the minimap in world space.
	/// </summary>
	public override void DrawMinimapObjects(Color colorScale, RotRect viewRect, float pixelScale, RotRect minimapWorldBounds)
	{
		if (_perimeterRenderer != null)
		{
			Circle c = GetPerimeterCircle(deterministic: false);
			_perimeterRenderer.InnerRadius = c.Radius;
			float oldThickness = _perimeterRenderer.Thickness;
			_perimeterRenderer.Thickness *= pixelScale;
			_perimeterRenderer.Draw(App.Graphics, c.Center, Color.White);
			_perimeterRenderer.Thickness = oldThickness;
		}
	}

	/// <summary>
	/// Returns the xml-formatted text to display on the specified ship on mouse-over.
	/// </summary>
	public override string GetShipMouseOverText(Ship ship, Color? overrideColor = null)
	{
		string name = GameMode.GetPlayerName(ship.Metadata.PlayerIndex);
		if (name != null)
		{
			return base.GetShipMouseOverText(ship, overrideColor) + "\n<nostyle>" + StringTools.EscapeForXml(name) + "</nostyle>";
		}
		return base.GetShipMouseOverText(ship, overrideColor);
	}

	/// <summary>
	/// Calculates the total value of every ship for the specified team.
	/// </summary>
	public int CalculateTeamValue(int team)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships.AllShips)
		{
			int shipTeam = Game.GetPlayerState(ship.Metadata.PlayerIndex, deterministic: false).Team;
			if (shipTeam == team && (ship.Sim == null || ship.IsSignificant))
			{
				total += ship.TotalPhysicalValue;
			}
		}
		return total;
	}

	/// <summary>
	/// Calculates the total value of every ship for the specified player.
	/// </summary>
	public int CalculatePlayerValue(int playerIndex)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships.AllShips)
		{
			if (ship.Metadata.PlayerIndex == playerIndex && (ship.Sim == null || ship.IsSignificant))
			{
				total += ship.TotalPhysicalValue;
			}
		}
		return total;
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public virtual void OnPlayerForfeited(int playerIndex)
	{
		foreach (Ship ship in Sim.Ships.AllShips.Where((Ship s) => s.Metadata.PlayerIndex == playerIndex))
		{
			ship.Crew.DeleteAllAssigned();
			ship.Metadata.PlayerIndex = -3;
		}
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		base.OnPlayerLeft(playerIndex, playerID);
		int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
		if (team != -5)
		{
			OnPlayerForfeited(playerIndex);
		}
	}

	/// <summary>
	/// Returns the factor that changes the size of the nebula triangle grid.
	/// </summary>
	public override float GetNebulaSizeFactor()
	{
		return Rules.NebulaSizeFactor;
	}

	/// <summary>
	/// Returns all of the objects that should be used to calculate the perimeter of death.
	/// </summary>
	protected virtual IEnumerable<Circle> GetPerimeterDistanceObjects()
	{
		foreach (Ship ship in Sim.Ships)
		{
			yield return ship.WorldBoundingCircle;
		}
	}

	/// <summary>
	/// Sets the initial camera location and zoom for the local player.
	/// </summary>
	protected virtual void InitializeCamera()
	{
		Rect? totalBounds = null;
		bool isObserver = Game.LocalPlayerState.Team == -5;
		IEnumerable<Ship> enumerable;
		if (!isObserver)
		{
			IEnumerable<Ship> localPlayerShips = Sim.Ships.LocalPlayerShips;
			enumerable = localPlayerShips;
		}
		else
		{
			IEnumerable<Ship> localPlayerShips = Sim.Ships;
			enumerable = localPlayerShips;
		}
		IEnumerable<Ship> shipsToView = enumerable;
		foreach (Ship ship in shipsToView)
		{
			if (!isObserver)
			{
				Sim.PlayerInput.SelectShip(ship);
			}
			Rect bounds = ship.WorldBoundingCircle.BoundingRect;
			totalBounds = (totalBounds.HasValue ? Rect.BoundRects(totalBounds.Value, in bounds) : bounds);
		}
		if (totalBounds.HasValue)
		{
			Sim.Camera.WorldLocation = totalBounds.Value.Center;
			Sim.Camera.ViewController.ZoomToFit(totalBounds.Value.Size, instant: true);
		}
	}

	/// <summary>
	/// Spawns the ships for the specified player.
	/// </summary>
	/// <param name="ships">Will be filled with the spawn ships.</param>
	protected virtual void SpawnPlayer(int playerIndex, bool setControlGroups, bool addToSim = true, List<Ship>? ships = null)
	{
		MPPlayerInit player = Init.MPPlayers[playerIndex];
		for (int shipIndex = 0; shipIndex < player.Ships.Count; shipIndex++)
		{
			Ship ship = SpawnShip(player.PlayerID, playerIndex, shipIndex, setControlGroups, addToSim);
			if (ship != null)
			{
				ships?.Add(ship);
			}
		}
	}

	/// <summary>
	/// Spawns the specified ship for the specified player.
	/// </summary>
	protected virtual Ship? SpawnShip(MessengerID playerID, int playerIndex, int shipIndex, bool setControlGroup, bool addToSim = true)
	{
		Ship ship = LoadSpawnShip(playerIndex, shipIndex);
		if (!GameMode.IsShipLegal(playerIndex, shipIndex, ship))
		{
			ship.Dispose();
			return null;
		}
		if (setControlGroup && shipIndex < 10)
		{
			ship.Metadata.AddControlGroupForCommandablePlayers(shipIndex, Init.MPPlayers, GameMode);
		}
		ship.InitializeToMax();
		MPPlayerInit player = Init.MPPlayers[playerIndex];
		if (player.IsAIPlayer)
		{
			ship.AI = new ShipAI(GameApp.Rules.ShipAIs[player.AIType.Value]);
		}
		if (addToSim)
		{
			Sim.Ships.Add(ship, giveDefaultCommand: true);
		}
		Sim.AddOneTimePreDrawCallback(delegate
		{
			if (ship.ExistsInSim(Sim))
			{
				ship.Renderer.AnimateFtlJumpIn(ship.TransformRotationToWorld(ship.FlightDirection));
			}
		});
		return ship;
	}

	/// <summary>
	/// Loads and returns a ship to spawn for the specified player.
	/// </summary>
	protected virtual Ship LoadSpawnShip(int playerIndex, int shipIndex)
	{
		MPPlayerInit player = Init.MPPlayers[playerIndex];
		MPShipInit shipInit = player.Ships[shipIndex];
		return LoadSpawnShip(playerIndex, shipIndex, shipInit);
	}

	/// <summary>
	/// Loads and returns a ship to spawn for the specified player.
	/// </summary>
	protected Ship LoadSpawnShip(int playerIndex, int shipIndex, MPShipInit shipInit)
	{
		if (shipInit == null)
		{
			throw new ArgumentNullException("shipInit");
		}
		using MemoryStream ms = new MemoryStream(shipInit.ShipData);
		try
		{
			Ship ship = Ship.Load(ms, shipInit.ShipName, playerIndex, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: false, builtByPlayer: true, 0uL);
			if (!GameMode.IsShipLegal(playerIndex, shipIndex, ship))
			{
				throw new InvalidOperationException("Player " + GameMode.GetPlayerName(playerIndex) + " tried to spawn an illegal ship.");
			}
			return ship;
		}
		catch
		{
			ErrorReporter.AttachFilesOnCrash.Add((shipInit.ShipData, shipInit.ShipName + ".ship"));
			throw;
		}
	}

	/// <summary>
	/// Assigns the specified ships to their starting positions.
	/// </summary>
	protected virtual void PositionStartingShips(List<Ship> ships)
	{
		Dictionary<int, Dictionary<int, List<Ship>>> teams = new Dictionary<int, Dictionary<int, List<Ship>>>();
		foreach (Ship ship in ships)
		{
			int player = ship.Metadata.PlayerIndex;
			int team = Game.GetPlayerState(player, deterministic: true).Team;
			if (!teams.TryGetValue(team, out var teamPlayers))
			{
				teams.Add(team, teamPlayers = new Dictionary<int, List<Ship>>());
			}
			if (!teamPlayers.TryGetValue(player, out var playerShips))
			{
				teamPlayers.Add(player, playerShips = new List<Ship>());
			}
			playerShips.Add(ship);
		}
		float maxTeamHeight = float.MinValue;
		foreach (Dictionary<int, List<Ship>> teamPlayers2 in from kvp in teams
			orderby kvp.Key
			select kvp.Value)
		{
			Rect teamBounds = default;
			foreach (List<Ship> playerShips2 in from kvp in teamPlayers2
				orderby kvp.Key
				select kvp.Value)
			{
				PositionShipsInPattern(playerShips2, Rules.SpawnPatterns, 0f, Vector2.Zero, Rules.DistBetweenShipsInPattern, out var playerBounds);
				float yOffset = teamBounds.Bottom - playerBounds.Top + Rules.DistBetweenPlayersOnTeam;
				playerBounds.Y += yOffset;
				foreach (Ship ship2 in playerShips2)
				{
					Vector2 center = ship2.WorldCenter;
					center.Y += yOffset;
					ship2.WorldCenter = center;
				}
				teamBounds = ((!(teamBounds == default(Rect))) ? Rect.BoundRects(in teamBounds, in playerBounds) : playerBounds);
			}
			maxTeamHeight = Mathx.Max(maxTeamHeight, teamBounds.Height);
			foreach (List<Ship> playerShips3 in from kvp in teamPlayers2
				orderby kvp.Key
				select kvp.Value)
			{
				foreach (Ship ship3 in playerShips3)
				{
					ship3.WorldCenter -= teamBounds.Center;
				}
			}
		}
		float radius;
		if (teams.Count <= 1)
		{
			radius = 0f;
		}
		else if (teams.Count == 2)
		{
			radius = Init.FleetDistance;
		}
		else
		{
			float edgeLength = Init.FleetDistance + maxTeamHeight / 2f;
			radius = edgeLength * (1f / Mathx.Cos((float)Math.PI / (float)teams.Count)) / 2f;
		}
		int teamIndex = 0;
		foreach (Dictionary<int, List<Ship>> teamPlayers3 in from kvp in teams
			orderby kvp.Key
			select kvp.Value)
		{
			Angle a = (float)Angle.ThreeSixty / (float)teams.Count * (float)teamIndex;
			Vector2 offset = new Vector2(0f - radius, 0f);
			foreach (List<Ship> playerShips4 in from kvp in teamPlayers3
				orderby kvp.Key
				select kvp.Value)
			{
				foreach (Ship ship4 in playerShips4)
				{
					Vector2 center2 = (ship4.WorldCenter + offset).RotateAroundOrigin(a);
					ship4.WorldRotation += (float)a;
					ship4.WorldCenter = center2;
				}
			}
			teamIndex++;
		}
	}

	/// <summary>
	/// Positions the specified ships as close as possible to the center of the playing area but not too close to other ships.
	/// </summary>
	protected void PositionShipsNearCenter(List<Ship> ships, float minDistanceFromCenter, float minDistanceFromOthers, Angle angleIncrement, float radiusIncrement, Predicate<Ship> avoidShipCondition)
	{
		PositionShipsInPattern(ships, Rules.SpawnPatterns, Angle.Zero, Vector2.Zero, Rules.DistBetweenShipsInPattern, out var playerBounds);
		Circle bounds = Circle.Zero;
		foreach (Ship ship in ships)
		{
			bounds = Circle.BoundCircles(bounds, ship.WorldBoundingCircle);
		}
		minDistanceFromOthers += bounds.Radius;
		Angle randAngle = Sim.Rand.Angle();
		float r = minDistanceFromCenter;
		while (true)
		{
			Angle a = Angle.Zero;
			while ((float)a < (float)Angle.ThreeSixty)
			{
				Angle ang = (float)a + (float)randAngle;
				Vector2 spawnCenter = Vector2.FromAngle(ang) * r;
				if (_AllowSpawnLocation(spawnCenter))
				{
					Ship closestShip = GetClosestShip(spawnCenter, (Ship s) => s.IsEnemiesWith(ships[0]));
					Direction rot = ((closestShip != null) ? spawnCenter.DirectionTo(closestShip.DetWorldCenter) : ((Direction)((float)ang + (float)Angle.OneEighty)));
					PositionShipsInPattern(ships, Rules.SpawnPatterns, rot, spawnCenter, Rules.DistBetweenShipsInPattern, out playerBounds);
					return;
				}
				a = (float)a + (float)angleIncrement;
			}
			r += radiusIncrement;
		}
		bool _AllowSpawnLocation(Vector2 center)
		{
			Circle checkCircle = new Circle(in center, minDistanceFromOthers);
			SimShipsManager ships2 = Sim.Ships;
			Predicate<Ship> condition = avoidShipCondition;
			if (ships2.DetHasIntersectingWith(checkCircle, approximate: true, null, condition))
			{
				return false;
			}
			if (Sim.Nebulas.GetDominantInsideType(center, NebulaFeatherType.AvoidDistance).HasValue)
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Returns the ship that is closest to the specified point.
	/// </summary>
	protected Ship? GetClosestShip(Vector2 loc, Predicate<Ship>? condition = null)
	{
		Ship closestShip = null;
		float closestDist = float.MaxValue;
		foreach (Ship ship in Sim.Ships)
		{
			if (condition == null || condition(ship))
			{
				float dist = ship.DetWorldBoundingCircle.DistanceTo(in loc);
				if (dist < closestDist)
				{
					closestShip = ship;
					closestDist = dist;
				}
			}
		}
		return closestShip;
	}

	/// <summary>
	/// Positions the specified ships using an appropriate spawn pattern.
	/// </summary>
	protected static void PositionShipsInPattern(List<Ship> playerShips, Vector2[][] spawnPatterns, Angle rot, Vector2 patternCenter, float shipDist, out Rect playerBounds)
	{
		shipDist += playerShips.Max((Ship ship) => ship.WorldBoundingRadius) * 2f;
		Vector2[] spawnPattern = spawnPatterns[playerShips.Count - 1];
		playerBounds = default;
		for (int i = 0; i < playerShips.Count; i++)
		{
			Ship s = playerShips[i];
			s.WorldRotation = (Direction)(0f - (float)s.FlightDirection) + rot;
			s.WorldCenter = patternCenter + spawnPattern[i].RotateAroundOrigin(rot) * shipDist;
			Rect shipBounds = s.WorldBoundingCircle.BoundingRect;
			if (playerBounds == default(Rect))
			{
				playerBounds = shipBounds;
			}
			else
			{
				playerBounds = Rect.BoundRects(in playerBounds, in shipBounds);
			}
		}
	}

	/// <summary>
	/// Fills the specified dictionary with any additional tag locs that should be considered when spawning game objects.
	/// </summary>
	protected virtual void GetExtraTagLocs(Dictionary<ID<SimObjectSpawner>, List<Circle>> extraTagLocs)
	{
	}

	/// <summary>
	/// Returns the current perimeter circle.
	/// </summary>
	protected virtual Circle GetPerimeterCircle(bool deterministic)
	{
		Circle ret = InitialPerimeter.Value;
		if (Init.ShrinkingPerimeter && TimeRemaining.HasValue)
		{
			if (deterministic)
			{
				ret.Radius *= TimeRemaining.Value / Init.TotalTime;
			}
			else
			{
				ret.Radius *= _circleRadiusFactor.Lerp(Sim.FixedUpdater.TValue);
			}
		}
		return ret;
	}

	/// <summary>
	/// Called when the perimeter should be drawn.
	/// </summary>
	private void OnDrawPerimeter(object? sender, EventArgs e)
	{
		Circle c = GetPerimeterCircle(deterministic: false);
		if (!c.Contains(Sim.WorldViewRect))
		{
			_perimeterRenderer.InnerRadius = c.Radius;
			float oldThickness = _perimeterRenderer.Thickness;
			_perimeterRenderer.Thickness *= Mathx.Pow(Sim.Camera.WorldUniformScale, Rules.PerimeterCircleThicknessZoomExponent);
			_perimeterRenderer.Draw(App.Graphics, c.Center, Color.White);
			_perimeterRenderer.Thickness = oldThickness;
		}
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected abstract PvpModeRules GetPvpModeRules();

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected abstract string GetKeyStringGroup();
}
