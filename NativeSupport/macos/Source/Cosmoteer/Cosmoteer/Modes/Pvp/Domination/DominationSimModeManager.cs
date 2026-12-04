using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// The base class for PvP domination-style sim modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DominationMode")]
internal class DominationSimModeManager : PvpSimModeManager
{
	private readonly List<CapturePoint> _capturePoints = new List<CapturePoint>();

	private readonly List<SpawnPoint> _spawnPoints = new List<SpawnPoint>();

	[Serialize]
	private Time _timeToNextIncome;

	private readonly Dictionary<(int PlayerIndex, int ShipIndex), Task<Ship>> _shipRespawnCache = new Dictionary<(int, int), Task<Ship>>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new DominationModeRules Rules => GameApp.Rules.DominationMode;

	/// <summary>
	/// Gets the DominationGameModeManager for the current game.
	/// </summary>
	public new DominationGameModeManager GameMode => (DominationGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new DominationInit Init => GameMode.Init;

	/// <summary>
	/// Gets a collection of all the capture points.
	/// </summary>
	public IReadOnlyList<CapturePoint> CapturePoints => _capturePoints;

	/// <summary>
	/// Gets a collection of all the spawn points.
	/// </summary>
	public IReadOnlyList<SpawnPoint> SpawnPoints => _spawnPoints;

	/// <summary>
	/// Creates a new DominationSimModeManager for the specified SimRoot.
	/// </summary>
	public DominationSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Reads a new DominationSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected DominationSimModeManager(GenericSerialReader reader)
		: base(reader)
	{
		InitDominationMap(initDoodads: false, out NebulaSpawner.NebulaSymmetry _);
		for (int i = 0; i < _capturePoints.Count; i++)
		{
			reader.ReadContentFromPath($"CapturePoints/{i}", _capturePoints[i]);
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this sim mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		foreach (Task<Ship> shipTask in _shipRespawnCache.Values)
		{
			shipTask.Result.Dispose();
		}
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		foreach (CapturePoint cp in _capturePoints)
		{
			cp.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		InitDominationMap(initDoodads: true, out NebulaSpawner.NebulaSymmetry nebulaSymmetry);
		using (DataStack.PushStackFrame(nebulaSymmetry))
		{
			base.InitSimRoot();
		}
		_timeToNextIncome = Rules.IncomeInterval;
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public override void OnSimStarting(bool loaded)
	{
		base.OnSimStarting(loaded);
		for (int i = 0; i < Init.MPPlayers.Count; i++)
		{
			MPPlayerInit playerInit = Init.MPPlayers[i];
			for (int j = 0; j < playerInit.Ships.Count; j++)
			{
				RefreshCachedShip(i, j);
			}
		}
	}

	/// <summary>
	/// Called by the SimRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public override void OnInputTick(Time dt)
	{
		base.OnInputTick(dt);
		if (GameMode.IsBattleEnded)
		{
			return;
		}
		int capturePoints;
		if (GameMode.Teams.Count > 1 && GameMode.CountUndefeatedTeams() <= 1)
		{
			GetWinningTeam(out var winningTeam, out capturePoints, requireUncontested: false);
			GameMode.EndBattle(winningTeam);
			return;
		}
		GetWinningTeam(out var winningTeam2, out var capturePoints2, requireUncontested: true);
		if (winningTeam2.HasValue && capturePoints2 == _capturePoints.Count)
		{
			GameMode.EndBattle(winningTeam2);
		}
		else if (TimeRemaining.HasValue && TimeRemaining.Value <= 0f)
		{
			GetWinningTeam(out winningTeam2, out capturePoints, requireUncontested: false);
			if (winningTeam2.HasValue)
			{
				GameMode.EndBattle(winningTeam2);
			}
		}
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic at a fixed rate after the simulation updates.
	/// </summary>
	public override void FixedUpdate()
	{
		base.FixedUpdate();
		if (GameMode.IsBattleEnded)
		{
			return;
		}
		foreach (Ship ship in Sim.Ships)
		{
			if (ship.IsJunk && !ship.Rules.ImmuneToEnvDamage)
			{
				using (Sim.PushCurrentActionSourcePlayer(ship.Metadata.PlayerIndex))
				{
					ship.ApplyContinuousDamage(Rules.JunkDamageChancePerTick, Rules.JunkDamageFractionPerTick);
				}
			}
		}
		foreach (SpawnPoint sp in _spawnPoints)
		{
			using TempList<Ship> enemyShips = TempList<Ship>.Alloc();
			Sim.Ships.DetFindIntersectingWith(sp.Circle, enemyShips, approximate: false, false, (Ship s) =>
			{
				int team2 = s.Metadata.Team;
				return team2 >= 0 && team2 != sp.Team;
			});
			foreach (Ship ship2 in enemyShips)
			{
				ship2.ApplyContinuousDamage(sp.Rules.EnemyDamageChancePerTick, sp.Rules.EnemyDamageFractionPerTick, Rules.PerimeterDamageMediaEffects);
			}
		}
		_timeToNextIncome -= Sim.FixedUpdater.Interval;
		if (!(_timeToNextIncome <= Time.Zero))
		{
			return;
		}
		foreach (int team in GameMode.Teams)
		{
			GameMode.AddTeamIncome(team, GetTeamIncome(team));
		}
		_timeToNextIncome += Rules.IncomeInterval;
	}

	/// <summary>
	/// Returns whether and why construction is legal or illegal for the specified ship.
	/// </summary>
	public override ConstructionLegality GetConstructionLegality(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!Init.ShipConstruction)
		{
			return ConstructionLegality.IllegalUnknown;
		}
		if (ship.IsSelfDestructing)
		{
			return ConstructionLegality.IllegalSelfDestructing;
		}
		if (ship.IsJunk)
		{
			return ConstructionLegality.IllegalUnknown;
		}
		return ConstructionLegality.Legal;
	}

	/// <summary>
	/// Returns how construction and repairs for the specified ship should be performed and paid for.
	/// </summary>
	public override ConstructionMode GetConstructionMode(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		SpawnPoint sp = GetSpawnPointForPlayer(ship.Metadata.PlayerIndex);
		if (sp == null || !sp.Circle.Contains(ship.DetWorldBoundingCircle))
		{
			return ConstructionMode.CrewResources;
		}
		return ConstructionMode.InstantCredits;
	}

	/// <summary>
	/// Returns whether it should be possible to add crew to the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowAddCrew(Ship ship, bool automatic)
	{
		return GetSpawnPointForPlayer(ship.Metadata.PlayerIndex)?.Circle.Contains(ship.DetWorldBoundingCircle) ?? false;
	}

	/// <summary>
	/// Returns whether it should be possible to remove crew from the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowRemoveCrew(Ship ship, bool automatic, out bool givesRefund)
	{
		givesRefund = false;
		return AllowAddCrew(ship, automatic);
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public override int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		updateCrewAllegiance = null;
		if (ship.Crew.Assigned.Count == 0 || !ship.Commands.HasSignificantCommandParts)
		{
			return -3;
		}
		return ship.Metadata.PlayerIndex;
	}

	/// <summary>
	/// Returns the income for the specified team.
	/// </summary>
	public int GetTeamIncome(int team)
	{
		int total = Init.BasicIncome;
		foreach (CapturePoint cp in _capturePoints)
		{
			if (cp.Team == team)
			{
				total += cp.Income;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the income for the specified player.
	/// </summary>
	public int GetPlayerIncome(int playerIndex)
	{
		if (GameMode.IsPlayerDefeated(playerIndex))
		{
			return 0;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		int income = GetTeamIncome(team);
		if (!Init.ShareTeamFunds)
		{
			income /= GameMode.CountPlayersOnTeam(team, undefeated: true);
		}
		return income;
	}

	/// <summary>
	/// Returns the current total value of the specified player's fleet.
	/// </summary>
	public int GetPlayerFleetValue(int playerIndex)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships.AllShips)
		{
			if (ship.Metadata.PlayerIndex == playerIndex)
			{
				total += ship.TotalPhysicalValue;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the current total value of the specified team's fleet.
	/// </summary>
	public int GetTeamFleetValue(int team)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships.AllShips)
		{
			if (ship.Metadata.Team == team)
			{
				total += ship.TotalPhysicalValue;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the unused amount of the player's maximum fleet value.
	/// </summary>
	public int GetPlayerRemainingFleetValue(int playerIndex)
	{
		int max = GameMode.GetPlayerMaxFleetValue(playerIndex);
		int cur = (Init.ShareTeamFunds ? GetTeamFleetValue(Game.GetPlayerState(playerIndex, deterministic: false).Team) : GetPlayerFleetValue(playerIndex));
		return max - cur;
	}

	/// <summary>
	/// Returns the number of capture points owned by the specified team.
	/// </summary>
	public int CountTeamCapturePoints(int team, bool requireUncontested)
	{
		return Enumerable.Count(_capturePoints, (CapturePoint cp) => cp.Team == team && (!requireUncontested || !cp.IsContested));
	}

	/// <summary>
	/// Returns whether the specified team has unlimited radar.
	/// </summary>
	public override bool TeamHasUnlimitedRadar(int team)
	{
		return TeamHasUnlimitedSightRange(team);
	}

	/// <summary>
	/// Fills the specified collection with any custom sight circles for the specified team.
	/// </summary>
	public override void GetCustomSightCircles(int team, ICollection<(Circle, object)> sightCircles)
	{
		foreach (SpawnPoint sp in _spawnPoints)
		{
			if (sp.Team == team)
			{
				sightCircles.Add((sp.SightCircle, sp));
			}
		}
	}

	/// <summary>
	/// Returns any mode-specific world-space rectangles that should be visible in the minimap.
	/// </summary>
	public override IEnumerable<RotRect> GetMinimapViewRects(Direction minimapRot)
	{
		foreach (CapturePoint cp in _capturePoints)
		{
			yield return cp.Circle.BoundingRect.RotateAroundCenter(minimapRot);
		}
		foreach (SpawnPoint sp in _spawnPoints)
		{
			yield return sp.Circle.BoundingRect.RotateAroundCenter(minimapRot);
		}
	}

	/// <summary>
	/// Draws any mode-specific game objects onto the minimap in world space.
	/// </summary>
	public override void DrawMinimapObjects(Color colorScale, RotRect viewRect, float pixelScale, RotRect minimapWorldBounds)
	{
		base.DrawMinimapObjects(colorScale, viewRect, pixelScale, minimapWorldBounds);
		foreach (CapturePoint cp in _capturePoints)
		{
			cp.DrawForMinimap(pixelScale);
		}
		foreach (SpawnPoint sp in _spawnPoints)
		{
			sp.DrawForMinimap(pixelScale);
		}
	}

	/// <summary>
	/// Writes the current state of this SimModeManager to the specified GenericSerialWriter.
	/// </summary>
	protected override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("CapturePoints", _capturePoints);
	}

	/// <summary>
	/// Should be called after ship initialization data is changed to refresh the cached ship.
	/// </summary>
	public void RefreshCachedShip(int playerIndex, int shipIndex)
	{
		MPShipInit shipInit = Init.MPPlayers[playerIndex].Ships[shipIndex];
		_shipRespawnCache[(playerIndex, shipIndex)] = Task.Run(() => LoadSpawnShip(playerIndex, shipIndex, shipInit));
	}

	/// <summary>
	/// Should be called when a player removes a ship from their lineup.
	/// </summary>
	public void OnShipRemoved(int playerIndex, int shipIndex)
	{
		for (int i = shipIndex; i < 5; i++)
		{
			(int, int) key = (playerIndex, i);
			(int, int) nextKey = (playerIndex, i + 1);
			_shipRespawnCache.Remove(key);
			if (_shipRespawnCache.TryGetValue(nextKey, out Task<Ship> task))
			{
				_shipRespawnCache.Remove(nextKey);
				_shipRespawnCache[key] = task;
			}
		}
	}

	/// <summary>
	/// Spawns a new ship for the specified player.
	/// </summary>
	public void SpawnNewShip(int playerIndex, int shipIndex, bool setControlGroup)
	{
		SpawnPoint sp = GetSpawnPointForPlayer(playerIndex);
		MPPlayerInit player = Init.MPPlayers[playerIndex];
		Ship newShip = SpawnShip(player.PlayerID, playerIndex, shipIndex, setControlGroup, addToSim: false);
		if (newShip == null)
		{
			throw new Exception("Attempted to spawn an illegal ship.");
		}
		newShip.WorldRotation = sp.SpawnOrientation - (float)newShip.FlightDirection;
		newShip.WorldCenter = sp.Circle.Center;
		Algorithms.SeparateCircles(Sim.Rand, 1, Sim.Ships.Count, _GetShipCircle, _SetShipCenter, _GetShipsNormal);
		Sim.Ships.Add(newShip, giveDefaultCommand: true);
		Circle _GetShipCircle(int i)
		{
			Circle c = ((i == 0) ? newShip.WorldBoundingCircle : Sim.Ships[i - 1].DetWorldBoundingCircle);
			c.Radius *= Rules.SpawnSeparationRadiusFactor;
			return c;
		}
		Vector2 _GetShipsNormal(int i1, int i2)
		{
			Vector2 p1 = ((i1 == 0) ? newShip.WorldCenter : Sim.Ships[i1 - 1].DetWorldCenter);
			return (((i2 == 0) ? newShip.WorldCenter : Sim.Ships[i2 - 1].DetWorldCenter) - p1).Normalize();
		}
		void _SetShipCenter(int i, Vector2 center)
		{
			newShip.WorldCenter = center;
		}
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public override void OnPlayerForfeited(int playerIndex)
	{
		base.OnPlayerForfeited(playerIndex);
		PlayerState playerState = Game.GetPlayerState(playerIndex, deterministic: true);
		int money = playerState.Money;
		playerState.Money = 0;
		using TempList<PlayerState> teamPlayers = TempList<PlayerState>.Alloc(GameMode.GetPlayersOnTeam(playerState.Team));
		teamPlayers.Remove(playerState);
		teamPlayers.RemoveAll((PlayerState ps) => GameMode.IsPlayerDefeated(ps.Index));
		while (teamPlayers.Count > 0)
		{
			playerState = teamPlayers[0];
			int amount = money / teamPlayers.Count;
			playerState.AddMoney(amount);
			money -= amount;
			teamPlayers.RemoveAt(0);
		}
	}

	/// <summary>
	/// Returns all of the objects that should be used to calculate the perimeter of death.
	/// </summary>
	protected override IEnumerable<Circle> GetPerimeterDistanceObjects()
	{
		foreach (CapturePoint cp in CapturePoints)
		{
			yield return cp.Circle;
		}
		foreach (SpawnPoint sp in SpawnPoints)
		{
			yield return sp.Circle;
		}
	}

	/// <summary>
	/// Outputs the team that has more capture points than any other team, or -1 if no team qualifies.
	/// Returns true if there is a winning team.
	/// </summary>
	private void GetWinningTeam(out int? winningTeam, out int capturePoints, bool requireUncontested)
	{
		winningTeam = null;
		capturePoints = int.MinValue;
		foreach (int team in GameMode.Teams)
		{
			if (!GameMode.HasTeamForfeited(team))
			{
				int count = CountTeamCapturePoints(team, requireUncontested);
				if (count > capturePoints)
				{
					winningTeam = team;
					capturePoints = count;
				}
				else if (count == capturePoints)
				{
					winningTeam = null;
				}
			}
		}
	}

	/// <summary>
	/// Initializes the domination map.
	/// </summary>
	private void InitDominationMap(bool initDoodads, out NebulaSpawner.NebulaSymmetry nebulaSymmetry)
	{
		DominationMap map = DominationMap.Generate(Rules, Init.MapStyle, Init, out nebulaSymmetry);
		foreach (var (cp, genIndex) in map.CapturePoints)
		{
			_capturePoints.Add(cp);
			Sim.Components.Add(cp);
			SimulationGenerator[]? randomGenerators = cp.Rules.RandomGenerators;
			if (randomGenerators != null)
			{
				randomGenerators[genIndex].Generate(Sim, Sim.Rand, loadInstantly: true, cp.Location, cp.Rules.Radius, addExistingSpawnTags: false, null, map.SpawnFlags);
			}
		}
		foreach (SpawnPoint sp in map.SpawnPoints)
		{
			_spawnPoints.Add(sp);
			Sim.Components.Add(sp);
		}
		if (!initDoodads)
		{
			return;
		}
		foreach (DominationMap.DoodadSpawnInfo doodad in map.Doodads)
		{
			SimSpawner.SpawnConditions? conditions = doodad.Conditions;
			if (conditions == null || conditions.CheckConditions(Sim, 0, Vector2.Zero, map.SpawnFlags))
			{
				using TempFastRand rand = TempFastRand.Alloc(doodad.Seed);
				doodad.Rules.SpawnAt(Sim, doodad.Location, doodad.Rotation, rand, null, null, null, loadInstantly: true);
			}
		}
	}

	/// <summary>
	/// Clears the domination map, removing all ships, capture points, and spawn points.
	/// </summary>
	private void ClearDominationMap()
	{
		while (Sim.Ships.Count > 0)
		{
			Sim.Ships.Remove(Sim.Ships[0], dispose: true, handleLostShip: false);
		}
		foreach (CapturePoint cp in _capturePoints)
		{
			Sim.Components.Remove(cp);
		}
		_capturePoints.Clear();
		foreach (SpawnPoint sp in _spawnPoints)
		{
			Sim.Components.Remove(sp);
		}
		_spawnPoints.Clear();
	}

	/// <summary>
	/// Fills the specified dictionary with any additional tag locs that should be considered when spawning game objects.
	/// </summary>
	protected override void GetExtraTagLocs(Dictionary<ID<SimObjectSpawner>, List<Circle>> extraTagLocs)
	{
		base.GetExtraTagLocs(extraTagLocs);
		List<Circle> spawnPoints = new List<Circle>();
		extraTagLocs.Add(new ID<SimObjectSpawner>("spawn_point"), spawnPoints);
		foreach (SpawnPoint sp in _spawnPoints)
		{
			spawnPoints.Add(sp.Circle);
		}
		List<Circle> capturePoints = new List<Circle>();
		extraTagLocs.Add(new ID<SimObjectSpawner>("capture_point"), capturePoints);
		foreach (CapturePoint cp in _capturePoints)
		{
			capturePoints.Add(cp.Circle);
		}
	}

	/// <summary>
	/// Sets the initial camera location and zoom for the local player.
	/// </summary>
	protected override void InitializeCamera()
	{
		Rect? totalBounds = null;
		if (Game.LocalPlayerState.Team == -5)
		{
			foreach (CapturePoint cp in _capturePoints)
			{
				Rect b = cp.Circle.BoundingRect;
				totalBounds = (totalBounds.HasValue ? new Rect?(Rect.BoundRects(totalBounds.Value, in b)) : new Rect?(b));
			}
			foreach (SpawnPoint sp in _spawnPoints)
			{
				Rect b2 = sp.Circle.BoundingRect;
				totalBounds = (totalBounds.HasValue ? new Rect?(Rect.BoundRects(totalBounds.Value, in b2)) : new Rect?(b2));
			}
		}
		else
		{
			totalBounds = GetSpawnPointForPlayer(Game.LocalPlayerIndex)?.Circle.BoundingRect;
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
	protected override void SpawnPlayer(int playerIndex, bool setControlGroups, bool addToSim = true, List<Ship>? ships = null)
	{
	}

	/// <summary>
	/// Loads and returns a ship to spawn for the specified player.
	/// </summary>
	protected override Ship LoadSpawnShip(int playerIndex, int shipIndex)
	{
		if (_shipRespawnCache.TryGetValue((playerIndex, shipIndex), out Task<Ship> shipTask))
		{
			Ship ship = shipTask.Result;
			RefreshCachedShip(playerIndex, shipIndex);
			return ship;
		}
		return base.LoadSpawnShip(playerIndex, shipIndex);
	}

	/// <summary>
	/// Returns the spawn point to use for the specified player.
	/// </summary>
	private SpawnPoint? GetSpawnPointForPlayer(int playerIndex)
	{
		if (playerIndex < 0)
		{
			return null;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		using TempList<SpawnPoint> teamSpawnPoints = TempList<SpawnPoint>.Alloc();
		teamSpawnPoints.AddRange(_spawnPoints.Where((SpawnPoint sp) => sp.Team == team));
		int num = GetPlayerNumberOnTeam(playerIndex, team);
		return teamSpawnPoints[num % teamSpawnPoints.Count];
	}

	/// <summary>
	/// Returns this player's number index on its team.
	/// </summary>s
	private int GetPlayerNumberOnTeam(int playerIndex, int team)
	{
		int n = 0;
		foreach (int p in GameMode.Players)
		{
			if (p == playerIndex)
			{
				return n;
			}
			int t = Game.GetPlayerState(p, deterministic: false).Team;
			if (t == team)
			{
				n++;
			}
		}
		throw new Exception("Specified playerIndex wasn't in the game!");
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "DominationMode";
	}
}
