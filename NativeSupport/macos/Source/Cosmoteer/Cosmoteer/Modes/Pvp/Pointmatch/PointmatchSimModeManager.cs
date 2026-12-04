using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// The base class for PvP pointmatch-style sim modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PointmatchSimModeManager : PvpSimModeManager
{
	/// <summary>
	/// Stores state information about a particular player.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class PlayerInfo
	{
		[Serialize]
		public Time? RespawnAt;

		[Serialize]
		public bool AutoRespawn;

		[Serialize]
		public int Score;

		public PlayerInfo(bool autoRespawn)
		{
			AutoRespawn = autoRespawn;
		}
	}

	/// <summary>
	/// Stores state information about a particular team.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class TeamInfo
	{
		[Serialize]
		public int Score;
	}

	[Serialize(ReadContentOnly = true)]
	private readonly SortedDictionary<int, PlayerInfo> _playerInfos = new SortedDictionary<int, PlayerInfo>();

	[Serialize(ReadContentOnly = true)]
	private readonly SortedDictionary<int, TeamInfo> _teamInfos = new SortedDictionary<int, TeamInfo>();

	private readonly Dictionary<(int PlayerIndex, int ShipIndex), Task<Ship>> _shipRespawnCache = new Dictionary<(int, int), Task<Ship>>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new PointmatchModeRules Rules => GetPointmatchModeRules();

	/// <summary>
	/// Gets the PointmatchGameModeManager for the current game.
	/// </summary>
	public new PointmatchGameModeManager GameMode => (PointmatchGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new PointmatchInit Init => GameMode.Init;

	/// <summary>
	/// Gets the number of points earned by the local player.
	/// </summary>
	public int LocalPlayerScore => GetPlayerScore(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the current rank of the local player among all players of all teams, starting at 0 for first place.
	/// </summary>
	public int LocalPlayerRank => GetPlayerRank(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the current rank of the local player within its team, starting at 0 for first place.
	/// </summary>
	public int LocalPlayerRankInTeam => GetPlayerRankInTeam(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the number of points earned by the local player's team.
	/// </summary>
	public int LocalTeamScore => GetTeamScore(Game.LocalPlayerState.Team);

	/// <summary>
	/// Gets the current rank of the local player's team, starting at 0 for first place.
	/// </summary>
	public int LocalTeamRank => GetTeamRank(Game.LocalPlayerState.Team);

	/// <summary>
	/// Gets the amount of time remaining until the local player respawns, or null if the local player is not waiting for a respawn.
	/// </summary>
	public Time? LocalPlayerRespawnDelayRemaining => GetPlayerRespawnDelayRemaining(Game.LocalPlayerIndex);

	/// <summary>
	/// Creates a new PointmatchSimModeManager for the specified SimRoot.
	/// </summary>
	protected PointmatchSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Creates a new PointmatchSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PointmatchSimModeManager(GenericSerialReader reader)
		: base(reader)
	{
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
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		base.InitSimRoot();
		foreach (int playerIndex in GameMode.Players)
		{
			MPPlayerInit player = Init.MPPlayers[playerIndex];
			_playerInfos.Add(playerIndex, new PlayerInfo(!Init.AllowChangeShips || player.IsAIPlayer));
			int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
			if (!_teamInfos.ContainsKey(team))
			{
				_teamInfos.Add(team, new TeamInfo());
			}
			for (int shipIndex = 0; shipIndex < player.Ships.Count; shipIndex++)
			{
				RefreshCachedShip(playerIndex, shipIndex);
			}
		}
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		int key;
		foreach (KeyValuePair<int, PlayerInfo> playerInfo in _playerInfos)
		{
			playerInfo.Deconstruct(out key, out var value);
			int playerIndex = key;
			PlayerInfo info = value;
			playerIndex.GetIntegrityHash(iHash);
			info.Score.GetIntegrityHash(iHash);
			if (info.RespawnAt.HasValue)
			{
				info.RespawnAt.Value.GetIntegrityHash(iHash);
			}
			else
			{
				Time.Zero.GetIntegrityHash(iHash);
			}
			info.AutoRespawn.GetIntegrityHash(iHash);
		}
		foreach (KeyValuePair<int, TeamInfo> teamInfo in _teamInfos)
		{
			teamInfo.Deconstruct(out key, out var value2);
			int team = key;
			TeamInfo info2 = value2;
			team.GetIntegrityHash(iHash);
			info2.Score.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Called by the SimRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public override void OnInputTick(Time dt)
	{
		base.OnInputTick(dt);
		if (!GameMode.IsBattleEnded && (_HasOneRemainingTeam() || HasTeamReachedGoal() || _HasTimeLimitExpired()))
		{
			GameMode.EndBattle(GetWinningTeams());
		}
		bool _HasOneRemainingTeam()
		{
			if (GameMode.Teams.Count > 1)
			{
				return GameMode.CountUndefeatedTeams() <= 1;
			}
			return false;
		}
		bool _HasTimeLimitExpired()
		{
			if (TimeRemaining.HasValue)
			{
				return TimeRemaining.Value <= 0f;
			}
			return false;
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
		foreach (int playerIndex in GameMode.Players)
		{
			PlayerInfo info = _playerInfos[playerIndex];
			if (info.RespawnAt.HasValue)
			{
				if (info.AutoRespawn && CanPlayerRespawn(playerIndex))
				{
					RespawnPlayer(playerIndex);
					info.RespawnAt = null;
				}
			}
			else if (ShouldRespawnPlayer(playerIndex))
			{
				DespawnPlayer(playerIndex, startRespawnTimer: true);
			}
		}
	}

	/// <summary>
	/// Adds points for the specified player and team.
	/// </summary>
	public void AddPoints(int playerIndex, int points)
	{
		PlayerInfo playerInfo = _playerInfos[playerIndex];
		playerInfo.Score += points;
		TeamInfo teamInfo = _teamInfos[Game.GetPlayerState(playerIndex, deterministic: true).Team];
		teamInfo.Score += points;
	}

	/// <summary>
	/// Returns the current number of points earned by the specified player.
	/// </summary>
	public int GetPlayerScore(int playerIndex)
	{
		return _playerInfos[playerIndex].Score;
	}

	/// <summary>
	/// Returns the current rank of the specified player among all players of all teams, starting with 0 for first place.
	/// </summary>
	public int GetPlayerRank(int playerIndex)
	{
		int rank = 0;
		int curScore = GetPlayerScore(playerIndex);
		foreach (var (p, info) in _playerInfos)
		{
			if (playerIndex != p && info.Score > curScore)
			{
				rank++;
			}
		}
		return rank;
	}

	/// <summary>
	/// Returns the current rank of the specified player within its team, starting with 0 for first place.
	/// </summary>
	public int GetPlayerRankInTeam(int playerIndex)
	{
		int rank = 0;
		int curScore = GetPlayerScore(playerIndex);
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		foreach (var (p, info) in _playerInfos)
		{
			int t = Game.GetPlayerState(p, deterministic: false).Team;
			if (playerIndex != p && t == team && info.Score > curScore)
			{
				rank++;
			}
		}
		return rank;
	}

	/// <summary>
	/// Returns the current number of points earned by the specified team.
	/// </summary>
	public int GetTeamScore(int team)
	{
		return _teamInfos[team].Score;
	}

	/// <summary>
	/// Returns the current rank of the specified team, starting at 0 for first place.
	/// </summary>
	public int GetTeamRank(int team)
	{
		int rank = 0;
		int curScore = GetTeamScore(team);
		foreach (var (t, info) in _teamInfos)
		{
			if (team != t && info.Score > curScore)
			{
				rank++;
			}
		}
		return rank;
	}

	/// <summary>
	/// Returns the amount of time remaining until the specified player respawns, or null if the specified player is not waiting for a respawn.
	/// </summary>
	public Time? GetPlayerRespawnDelayRemaining(int playerIndex)
	{
		if (GameMode.IsBattleEnded)
		{
			return null;
		}
		if (_playerInfos.TryGetValue(playerIndex, out PlayerInfo info) && info.RespawnAt.HasValue)
		{
			return Mathx.Max(info.RespawnAt.Value - Sim.LogicalTime, 0f);
		}
		return null;
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public override void OnPlayerForfeited(int playerIndex)
	{
		base.OnPlayerForfeited(playerIndex);
		_playerInfos[playerIndex].RespawnAt = null;
	}

	/// <summary>
	/// Returns whether the specified player will automatically respawn when the respawn timer reaches zero.
	/// </summary>
	public bool GetPlayerAutoRespawn(int playerIndex)
	{
		return _playerInfos[playerIndex].AutoRespawn;
	}

	/// <summary>
	/// Sets whether the specified player will automatically respawn when the respawn timer reaches zero.
	/// </summary>
	public void SetPlayerAutoRespawn(int playerIndex, bool autoRespawn)
	{
		_playerInfos[playerIndex].AutoRespawn = autoRespawn;
	}

	/// <summary>
	/// Returns whether the specified player can currently respawn.
	/// </summary>
	public bool CanPlayerRespawn(int playerIndex)
	{
		PlayerInfo info = _playerInfos[playerIndex];
		if (info.RespawnAt.HasValue && Sim.LogicalTime >= info.RespawnAt.Value)
		{
			return Init.MPPlayers[playerIndex].Ships.Count > 0;
		}
		return false;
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
	/// Returns whether the specified player should be respawned.
	/// </summary>
	private bool ShouldRespawnPlayer(int playerIndex)
	{
		if (!GameMode.HasPlayerForfeited(playerIndex))
		{
			return Sim.Ships.All((Ship s) => s.Metadata.PlayerIndex != playerIndex || !s.IsSignificant);
		}
		return false;
	}

	/// <summary>
	/// Performs any actions required to despawn the specified player's ships.
	/// </summary>
	protected virtual void DespawnPlayer(int playerIndex, bool startRespawnTimer)
	{
		foreach (Ship ship in Sim.Ships)
		{
			if (ship.Metadata.PlayerIndex == playerIndex)
			{
				ship.Crew.DeleteAllAssigned();
			}
		}
		if (startRespawnTimer)
		{
			_playerInfos[playerIndex].RespawnAt = Sim.LogicalTime + GetRespawnDelay();
			_playerInfos[playerIndex].AutoRespawn = !Init.AllowChangeShips || Init.MPPlayers[playerIndex].IsAIPlayer;
		}
	}

	/// <summary>
	/// Respawns the specified player's ships.
	/// </summary>
	protected virtual void RespawnPlayer(int playerIndex)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		SpawnPlayer(playerIndex, setControlGroups: true, addToSim: false, ships);
		PositionRespawnedShips(playerIndex, ships);
		foreach (Ship ship in ships)
		{
			Sim.Ships.Add(ship, giveDefaultCommand: true);
			ship.SetTemporaryInvulnerability(Rules.ShipSpawnInvulnerabilityDuration);
		}
		OnPlayerRespawned(playerIndex, ships);
		if (playerIndex != Game.LocalPlayerIndex)
		{
			return;
		}
		Sim.PlayerInput.ClearSelectedShips();
		Sim.PlayerInput.SelectShips(ships);
		Rect? boundingRect = null;
		foreach (Ship ship2 in ships)
		{
			Rect r = ship2.WorldBoundingCircle.BoundingRect;
			boundingRect = (boundingRect.HasValue ? new Rect?(Rect.BoundRects(boundingRect.Value, in r)) : new Rect?(r));
		}
		FixedPointFocusTarget focusTarget = new FixedPointFocusTarget(boundingRect.Value.Center);
		Sim.Camera.ViewController.FocusOn(focusTarget, append: false, playSound: false, cancelOnArrival: true, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
		Sim.Camera.ViewController.ZoomOutToFit(boundingRect.Value.Size);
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
	/// Sets the positions of the specified player's respawned ships.
	/// </summary>
	protected abstract void PositionRespawnedShips(int playerIndex, List<Ship> ships);

	/// <summary>
	/// Called whenever a player is respawned.
	/// </summary>
	protected virtual void OnPlayerRespawned(int playerIndex, List<Ship> ships)
	{
	}

	/// <summary>
	/// Returns whether any team has reached the goal points.
	/// </summary>
	private bool HasTeamReachedGoal()
	{
		if (Init.GoalPoints <= 0)
		{
			return false;
		}
		foreach (TeamInfo info in _teamInfos.Values)
		{
			if (info.Score >= Init.GoalPoints)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the team (or multiple teams, if tied) that have won the game.
	/// </summary>
	private List<int> GetWinningTeams()
	{
		List<int> ret = new List<int>();
		int winningPoints = int.MinValue;
		foreach (var (team, info) in _teamInfos)
		{
			if (!GameMode.HasTeamForfeited(team))
			{
				if (info.Score > winningPoints)
				{
					ret.Clear();
					ret.Add(team);
					winningPoints = info.Score;
				}
				else if (info.Score == winningPoints)
				{
					ret.Add(team);
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return GetPointmatchModeRules();
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected abstract PointmatchModeRules GetPointmatchModeRules();

	/// <summary>
	/// Returns the amount of time after which the player dies before they will respawn.
	/// </summary>
	protected abstract Time GetRespawnDelay();
}
