using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch.Arena;

/// <summary>
/// Implements multiplayer arena functionality on top of the base game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ArenaMode")]
internal class ArenaSimModeManager : PointmatchSimModeManager
{
	/// <summary>
	/// Stores arena-specific information about a particular ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class ShipInfo
	{
		[Serialize]
		public readonly int InitialOwner;

		[Serialize]
		public int RemainingPoints;

		[Serialize]
		public bool IsAbandoned;

		[Serialize]
		public int PrevValue;

		[Serialize(ReadContentOnly = true)]
		public readonly Dictionary<int, int> AccumulatedValueDamagePerPlayer = new Dictionary<int, int>();

		[Serialize(ReadContentOnly = true)]
		public readonly Dictionary<int, Queue<(int Damage, Time Time)>> RollingDamagePerPlayer = new Dictionary<int, Queue<(int, Time)>>();

		[Serialize]
		public int LastDamageTick = int.MinValue;

		[Serialize(ReadContentOnly = true)]
		public Dictionary<int, int> LastTickDamagePerPlayer = new Dictionary<int, int>();

		public ShipInfo()
		{
		}

		public ShipInfo(int initialOwner, int initialValue)
		{
			InitialOwner = initialOwner;
			PrevValue = initialValue;
		}

		/// <summary>
		/// Adds rolling damage for the specified player.
		/// </summary>
		public void AddRollingDamageForPlayer(int playerIndex, int damage, Time now)
		{
			if (!RollingDamagePerPlayer.TryGetValue(playerIndex, out Queue<(int, Time)> queue))
			{
				RollingDamagePerPlayer.Add(playerIndex, queue = new Queue<(int, Time)>());
			}
			queue.Enqueue((damage, now));
		}

		/// <summary>
		/// Adds last-tick damage for the specified player.
		/// </summary>
		public void AddLastTickDamageForPlayer(int playerIndex, int damage, int tick)
		{
			if (tick != LastDamageTick)
			{
				LastTickDamagePerPlayer.Clear();
				LastDamageTick = tick;
			}
			LastTickDamagePerPlayer.TryGetValue(playerIndex, out var curDamage);
			LastTickDamagePerPlayer[playerIndex] = curDamage + damage;
		}

		/// <summary>
		/// Removes any expired rolling damage for the specified player.
		/// </summary>
		public void ExpireRollingDamageForPlayer(int playerIndex, Time expireBefore)
		{
			if (RollingDamagePerPlayer.TryGetValue(playerIndex, out Queue<(int, Time)> queue))
			{
				while (queue.Count > 0 && queue.Peek().Item2 < expireBefore)
				{
					queue.Dequeue();
				}
			}
		}

		/// <summary>
		/// Removes any expired rolling damage for all players.
		/// </summary>
		public void ExpireRollingDamageForAllPlayers(Time expireBefore)
		{
			foreach (Queue<(int, Time)> queue in RollingDamagePerPlayer.Values)
			{
				while (queue.Count > 0 && queue.Peek().Item2 < expireBefore)
				{
					queue.Dequeue();
				}
			}
		}
	}

	/// <summary>
	/// Stores state information about a particular player.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class PlayerInfo
	{
		[Serialize]
		public int DamageReceived;

		[Serialize]
		public Time LastSpawnTime;

		[Serialize]
		public Time? DespawnTime;

		[Serialize]
		public float AccumulatedNotRespawningPenalty;
	}

	/// <summary>
	/// Stores state information about a particular team.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class TeamInfo
	{
		[Serialize]
		public int DamageReceived;
	}

	private const float FLOATING_TEXT_SCALE_EXP = 0.25f;

	private const float FLOATING_TEXT_MAX_SCALE = 3f;

	[Serialize(ReadContentOnly = true, Alias = "_shipInfos2")]
	private readonly Dictionary<Ship, ShipInfo> _shipInfos = new Dictionary<Ship, ShipInfo>();

	[Serialize(ReadContentOnly = true, Alias = "_playerInfos2")]
	private readonly SortedDictionary<int, PlayerInfo> _playerInfos = new SortedDictionary<int, PlayerInfo>();

	[Serialize(ReadContentOnly = true, Alias = "_teamInfos2")]
	private readonly SortedDictionary<int, TeamInfo> _teamInfos = new SortedDictionary<int, TeamInfo>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new ArenaModeRules Rules => GameApp.Rules.ArenaMode;

	/// <summary>
	/// Gets the ArenaGameModeManager for the current game.
	/// </summary>
	public new ArenaGameModeManager GameMode => (ArenaGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new ArenaInit Init => GameMode.Init;

	/// <summary>
	/// Gets whether the local player can manually respawn themselves.
	/// </summary>
	public bool CanLocalPlayerManualRespawn => CanPlayerManualRespawn(Game.LocalPlayerIndex);

	/// <summary>
	/// Gets the amount of time remaining until the local player can manually respawn.
	/// </summary>
	public Time LocalPlayerManualRespawnCooldownRemaining => GetPlayerManualRespawnCooldownRemaining(Game.LocalPlayerIndex);

	/// <summary>
	/// Creates a new ArenaSimModeManager for the specified SimRoot.
	/// </summary>
	public ArenaSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Creates a new ArenaSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ArenaSimModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		base.InitSimRoot();
		foreach (int playerIndex in GameMode.Players)
		{
			PlayerInfo playerInfo = new PlayerInfo();
			playerInfo.LastSpawnTime = Sim.LogicalTime;
			_playerInfos.Add(playerIndex, playerInfo);
			int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
			if (!_teamInfos.ContainsKey(team))
			{
				_teamInfos.Add(team, new TeamInfo());
			}
		}
		foreach (Ship ship in Sim.Ships)
		{
			GiveInitialPoints(ship);
		}
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public override void OnSimStarting(bool loaded)
	{
		base.OnSimStarting(loaded);
		Sim.Ships.Removed += OnShipRemoved;
	}

	/// <summary>
	/// Called when a part is damaged.
	/// </summary>
	public override void OnPartDamaged(Ship ship, Part part, int damage)
	{
		base.OnPartDamaged(ship, part, damage);
		if (part.ExistsInSim(Sim) && _shipInfos.TryGetValue(ship, out ShipInfo info) && info.RemainingPoints > 0)
		{
			AccumulateDamage(ship, info, part.WorldCenter);
			GiveKillCredit(ship, info);
		}
	}

	/// <summary>
	/// Called when a part is destroyed.
	/// This will be called in addition to OnPartDamaged().
	/// </summary>
	public override void OnPartDestroyed(Ship ship, Part part)
	{
		base.OnPartDestroyed(ship, part);
		if (_shipInfos.TryGetValue(ship, out ShipInfo info) && info.RemainingPoints > 0)
		{
			AccumulateDamage(ship, info, ship.TransformPointToWorld(part.LocalCenter));
			GiveKillCredit(ship, info);
		}
	}

	/// <summary>
	/// Called when a crew is killed.
	/// </summary>
	public override void OnCrewKilled(CrewSoul crew, Vector2 worldLoc, Ship? wasOnShip, Ship? wasAssignedToShip)
	{
		base.OnCrewKilled(crew, worldLoc, wasOnShip, wasAssignedToShip);
		if (wasAssignedToShip != null && _shipInfos.TryGetValue(wasAssignedToShip, out ShipInfo info) && info.RemainingPoints > 0)
		{
			AccumulateDamage(wasAssignedToShip, info, worldLoc);
			GiveKillCredit(wasAssignedToShip, info);
		}
	}

	/// <summary>
	/// Called when a ship is split into multiple ships.
	/// </summary>
	public override void OnShipSplit(Ship oldShip, IReadOnlyList<Ship> newShips)
	{
		base.OnShipSplit(oldShip, newShips);
		if (!_shipInfos.TryGetValue(oldShip, out ShipInfo oldShipInfo) || oldShipInfo.RemainingPoints <= 0)
		{
			return;
		}
		int largestInsignificantValue = int.MinValue;
		Vector2? largestInsignificantLoc = null;
		foreach (Ship newShip in newShips)
		{
			int newShipValue = newShip.TotalPhysicalValue;
			ShipInfo newShipInfo = new ShipInfo(oldShipInfo.InitialOwner, newShipValue);
			_shipInfos.Add(newShip, newShipInfo);
			newShip.ResetCaches();
			if (newShip.IsSignificant)
			{
				int valuePerPoint = oldShipInfo.PrevValue / oldShipInfo.RemainingPoints;
				int newShipPoints = (newShipInfo.RemainingPoints = newShipValue / valuePerPoint);
				oldShipInfo.RemainingPoints -= newShipPoints;
				oldShipInfo.PrevValue -= newShipValue;
				if (oldShipInfo.RemainingPoints <= 0)
				{
					break;
				}
			}
			else if (newShip.TotalPhysicalValue > largestInsignificantValue)
			{
				largestInsignificantLoc = newShip.WorldCenter;
			}
		}
		AccumulateDamage(oldShip, oldShipInfo, largestInsignificantLoc);
		GiveKillCredit(oldShip, oldShipInfo);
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
			if (!ship.Rules.ImmuneToEnvDamage && (ship.IsJunk || (_shipInfos.TryGetValue(ship, out ShipInfo info) && info.IsAbandoned)))
			{
				using (Sim.PushCurrentActionSourcePlayer(-1))
				{
					ship.ApplyContinuousDamage(Rules.JunkDamageChancePerTick, Rules.JunkDamageFractionPerTick);
				}
			}
		}
		foreach (var (playerIndex, info2) in _playerInfos)
		{
			if (info2.DespawnTime.HasValue && info2.DespawnTime.Value + Rules.RespawnDelay + Rules.NotRespawningPenaltyDelay < Sim.LogicalTime && !GameMode.IsPlayerDefeated(playerIndex))
			{
				int playerPoints = GetPlayerScore(playerIndex);
				if (playerPoints > 0)
				{
					info2.AccumulatedNotRespawningPenalty += (float)playerPoints * Rules.NotRespawningPenaltyFractionPerSecond * (float)Sim.FixedUpdater.Interval;
					int penalty = (int)Mathx.Floor(info2.AccumulatedNotRespawningPenalty);
					AddPoints(playerIndex, -penalty);
					info2.AccumulatedNotRespawningPenalty -= penalty;
				}
			}
		}
	}

	/// <summary>
	/// Returns the xml-formatted text to display on the specified ship on mouse-over.
	/// </summary>
	public override string GetShipMouseOverText(Ship ship, Color? overrideColor = null)
	{
		string text = base.GetShipMouseOverText(ship, overrideColor);
		int points = GetShipPoints(ship);
		if (points != 0)
		{
			text = text + "\n<nostyle>" + Strings.FormatText(GetKeyStringGroup() + "/ShipPointsFmt", points) + "</nostyle>";
		}
		return text;
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public override int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		if (GetShipPoints(ship) > 0)
		{
			updateCrewAllegiance = null;
			return ship.Metadata.PlayerIndex;
		}
		return base.GetAllegianceForReducedShip(ship, originalShip, out updateCrewAllegiance);
	}

	/// <summary>
	/// Adds damage received to the specified player.
	/// </summary>
	public void AddDamageReceived(int playerIndex, int damage)
	{
		PlayerInfo playerInfo = _playerInfos[playerIndex];
		playerInfo.DamageReceived += damage;
		TeamInfo teamInfo = _teamInfos[Game.GetPlayerState(playerIndex, deterministic: true).Team];
		teamInfo.DamageReceived += damage;
	}

	/// <summary>
	/// Returns the number of points that the specified ship is worth.
	/// </summary>
	public int GetShipPoints(Ship ship)
	{
		if (_shipInfos.TryGetValue(ship, out ShipInfo info))
		{
			return info.RemainingPoints;
		}
		return 0;
	}

	/// <summary>
	/// Returns the amount of damage received by the specified player.
	/// </summary>
	public int GetPlayerDamageReceived(int playerIndex)
	{
		return _playerInfos[playerIndex].DamageReceived;
	}

	/// <summary>
	/// Returns the amount of damage received by the specified team.
	/// </summary>
	public int GetTeamDamageReceived(int team)
	{
		return _teamInfos[team].DamageReceived;
	}

	/// <summary>
	/// Potentially modifies the A.I. attack value of the specified ship.
	/// </summary>
	public override void ModifyAIAttackValue(Ship sourceShip, Ship targetShip, ref float value)
	{
		float points = GetShipPoints(targetShip);
		value = points / value;
	}

	/// <summary>
	/// Manually respawns the specified player.
	/// </summary>
	public void ManualRespawn(int playerIndex)
	{
		DespawnPlayer(playerIndex, startRespawnTimer: true);
	}

	/// <summary>
	/// Returns whether the specified player can manually respawn themselves.
	/// </summary>
	public bool CanPlayerManualRespawn(int playerIndex)
	{
		if (!GetPlayerRespawnDelayRemaining(playerIndex).HasValue && GetPlayerManualRespawnCooldownRemaining(playerIndex) <= Time.Zero)
		{
			return !GameMode.IsPlayerDefeated(playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns the amount of time remaining until the specified player can manually respawn.
	/// </summary>
	public Time GetPlayerManualRespawnCooldownRemaining(int playerIndex)
	{
		return Mathx.Max(Rules.ManualRespawnCooldown - (Sim.LogicalTime - _playerInfos[playerIndex].LastSpawnTime), 0f);
	}

	/// <summary>
	/// Returns the total point value of all of the specified player's ships.
	/// </summary>
	public int GetPlayerTotalPointValue(int playerIndex)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships)
		{
			if (ship.Metadata.PlayerIndex == playerIndex && _shipInfos.TryGetValue(ship, out ShipInfo info))
			{
				total += info.RemainingPoints;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total physical value of all of the specified player's ships.
	/// </summary>
	public int GetPlayerTotalPhysicalValue(int playerIndex)
	{
		int total = 0;
		foreach (Ship ship in Sim.Ships)
		{
			if (ship.Metadata.PlayerIndex == playerIndex)
			{
				total += ship.TotalPhysicalValue;
			}
		}
		return total;
	}

	/// <summary>
	/// Performs any actions required to despawn the specified player's ships.
	/// </summary>
	protected override void DespawnPlayer(int playerIndex, bool startRespawnTimer)
	{
		base.DespawnPlayer(playerIndex, startRespawnTimer);
		_playerInfos[playerIndex].DespawnTime = Sim.LogicalTime;
		foreach (Ship ship in Sim.Ships)
		{
			if (_shipInfos.TryGetValue(ship, out ShipInfo info) && info.InitialOwner == playerIndex)
			{
				if (info.RemainingPoints <= 0)
				{
					ship.SelfDestruct(Rules.RespawnSelfDestructDuration, forceAllParts: true);
					continue;
				}
				info.PrevValue = ship.TotalPhysicalValue;
				info.IsAbandoned = true;
			}
		}
	}

	/// <summary>
	/// Sets the positions of the specified player's respawned ships.
	/// </summary>
	protected override void PositionRespawnedShips(int playerIndex, List<Ship> ships)
	{
		PositionShipsNearCenter(ships, Rules.MinRespawnDistanceFromCenter, Rules.MinRespawnDistanceFromOthers, Rules.RespawnCheckAngleIncrement, Rules.RespawnCheckDistanceIncrement, (Ship s) => !s.IsJunk);
		foreach (Ship ship in ships)
		{
			using TempList<Ship> junkShips = TempList<Ship>.Alloc();
			Sim.Ships.DetFindIntersectingWith(ship.DetWorldBoundingCircle, junkShips, approximate: true);
			foreach (Ship junkShip in junkShips)
			{
				Sim.Ships.Remove(junkShip, dispose: true, handleLostShip: false);
			}
		}
	}

	/// <summary>
	/// Called whenever a player is respawned.
	/// </summary>
	protected override void OnPlayerRespawned(int playerIndex, List<Ship> ships)
	{
		PlayerInfo info = _playerInfos[playerIndex];
		info.LastSpawnTime = Sim.LogicalTime;
		info.DespawnTime = null;
		foreach (Ship ship in ships)
		{
			GiveInitialPoints(ship);
		}
	}

	/// <summary>
	/// Gives the initial points to the specified ship.
	/// </summary>
	private void GiveInitialPoints(Ship ship)
	{
		ShipInfo info = new ShipInfo(ship.Metadata.PlayerIndex, ship.TotalPhysicalValue);
		info.RemainingPoints = (int)Mathx.Ceiling((float)ship.TotalPhysicalValue / Rules.ValuePerPoint);
		_shipInfos.Add(ship, info);
	}

	/// <summary>
	/// Accumulates damage and gives damage credit points for the specified ship since the last call to AccumulateDamage();
	/// </summary>
	/// <returns>The amount of value damage done since the last call to AccumulateDamage().</returns>
	private void AccumulateDamage(Ship ship, ShipInfo info, Vector2? location)
	{
		int newValue = ship.TotalPhysicalValue;
		int valueDamage = info.PrevValue - newValue;
		info.PrevValue = newValue;
		if (Sim.CurrentActionSourcePlayer != null)
		{
			_AccumulateDamageForPlayer(valueDamage, Sim.CurrentActionSourcePlayer.PlayerId);
		}
		else
		{
			if (info.LastTickDamagePerPlayer.Count <= 0)
			{
				return;
			}
			using TempList<(int, int)> players = TempList<(int, int)>.Alloc();
			int totalDamage = 0;
			foreach (var (player, lastTickDamage) in info.LastTickDamagePerPlayer)
			{
				players.Add((player, lastTickDamage));
				totalDamage += lastTickDamage;
			}
			players.Sort(((int Player, int LastTickDamage) p1, (int Player, int LastTickDamage) p2) => p2.LastTickDamage.CompareTo(p1.LastTickDamage));
			foreach (var item in players)
			{
				int player2 = item.Item1;
				int lastTickDamage2 = item.Item2;
				int damage = (int)Mathx.Ceiling((float)lastTickDamage2 / (float)totalDamage * (float)valueDamage);
				valueDamage -= damage;
				totalDamage -= lastTickDamage2;
				_AccumulateDamageForPlayer(damage, player2);
			}
		}
		void _AccumulateDamageForPlayer(int num3, int creditToPlayer)
		{
			if (num3 > 0)
			{
				if (info.RemainingPoints > 0)
				{
					info.AccumulatedValueDamagePerPlayer.TryGetValue(creditToPlayer, out var accumulatedDamage);
					accumulatedDamage += num3;
					int totalShipValue = ship.TotalPhysicalValue + accumulatedDamage;
					float valuePerPoint = (float)totalShipValue / (float)info.RemainingPoints;
					int points = (int)((float)accumulatedDamage / valuePerPoint);
					int pointsEarned = (AreEnemies(creditToPlayer, info.InitialOwner) ? points : (-points));
					if (creditToPlayer >= 0)
					{
						AddPoints(creditToPlayer, pointsEarned);
					}
					AddDamageReceived(info.InitialOwner, points);
					info.RemainingPoints -= points;
					accumulatedDamage -= (int)Mathx.Ceiling((float)points * valuePerPoint);
					info.AccumulatedValueDamagePerPlayer[creditToPlayer] = accumulatedDamage;
					DisplayDamagePoints(pointsEarned, creditToPlayer, location);
				}
				info.ExpireRollingDamageForPlayer(creditToPlayer, Sim.LogicalTime - Rules.RollingDamageTime);
				info.AddRollingDamageForPlayer(creditToPlayer, num3, Sim.LogicalTime);
				info.AddLastTickDamageForPlayer(creditToPlayer, num3, Sim.Tick);
			}
		}
	}

	/// <summary>
	/// Checks to see if the specified ship has been killed and awards points if it has.
	/// </summary>
	private void GiveKillCredit(Ship ship, ShipInfo info)
	{
		if (ship.IsSignificant || info.RemainingPoints <= 0)
		{
			return;
		}
		info.ExpireRollingDamageForAllPlayers(Sim.LogicalTime - Rules.RollingDamageTime);
		using (TempList<(int, int)> players = TempList<(int, int)>.Alloc())
		{
			int totalDamage = 0;
			foreach (var (player, queue2) in info.RollingDamagePerPlayer)
			{
				int totalDamageThisPlayer = 0;
				foreach (var item in queue2)
				{
					int damage = item.Item1;
					totalDamage += damage;
					totalDamageThisPlayer += damage;
				}
				if (totalDamageThisPlayer > 0)
				{
					players.Add((player, totalDamageThisPlayer));
				}
			}
			players.Sort(((int Player, int LastTickDamage) p1, (int Player, int LastTickDamage) p2) => p2.LastTickDamage.CompareTo(p1.LastTickDamage));
			foreach (var item2 in players)
			{
				int player2 = item2.Item1;
				int damage2 = item2.Item2;
				int points = (int)Mathx.Ceiling((float)damage2 / (float)totalDamage * (float)info.RemainingPoints);
				info.RemainingPoints -= points;
				totalDamage -= damage2;
				if (points > 0)
				{
					_GiveKillCredit(points, player2);
				}
			}
		}
		void _GiveKillCredit(int num2, int creditToPlayer)
		{
			int pointsEarned = (AreEnemies(creditToPlayer, info.InitialOwner) ? num2 : (-num2));
			if (creditToPlayer == Game.LocalPlayerIndex && pointsEarned > 0)
			{
				GameMode.AnimateEnemyDefeated(num2);
			}
			if (creditToPlayer >= 0)
			{
				AddPoints(creditToPlayer, pointsEarned);
			}
			AddDamageReceived(info.InitialOwner, num2);
			DisplayDamagePoints(pointsEarned, creditToPlayer, ship.WorldCenter);
		}
	}

	/// <summary>
	/// Displays the specified damage points to the specified player.
	/// </summary>
	private void DisplayDamagePoints(int points, int creditToPlayer, Vector2? location)
	{
		if (Settings.MPShowDamagePoints && points != 0 && creditToPlayer == Game.LocalPlayerIndex && location.HasValue && Sim.WorldViewRect.Contains(location.Value) && Sim.Ships.LocalPlayerSightCirclesContains(location.Value, deterministic: true))
		{
			GameGui gui = Game.Gui;
			string text = ((points >= 0) ? $"+{points}" : points.ToString());
			Vector2 value = location.Value;
			Color color = ((points >= 0) ? WidgetRules.Instance.Label.TextRenderer.Color : WidgetRules.Instance.BadTextColor);
			float scale = Mathx.Min(Mathx.Pow(Mathx.Abs(points), 0.25f), 3f);
			gui.CreateFloatingText(text, value, color, 1f, null, scale);
		}
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected override PointmatchModeRules GetPointmatchModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "ArenaMode";
	}

	/// <summary>
	/// Returns the amount of time after which the player dies before they will respawn.
	/// </summary>
	protected override Time GetRespawnDelay()
	{
		return Rules.RespawnDelay;
	}

	/// <summary>
	/// Called when a ship is removed from the game.
	/// </summary>
	private void OnShipRemoved(object? sender, Ship ship)
	{
		_shipInfos.Remove(ship);
	}
}
