using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Parts.Thrusters;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// The base class for PvP domination-style sim modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BuildBattleMode")]
internal class BuildBattleSimModeManager : PvpSimModeManager
{
	private readonly List<BuildBattleCapturePoint> _capturePoints = new List<BuildBattleCapturePoint>();

	private readonly List<BuildBattleBuildArea> _buildAreas = new List<BuildBattleBuildArea>();

	[Serialize]
	private Time _timeToNextPhase;

	[Serialize]
	private Time _timeToNextCapturePointIncome;

	[Serialize]
	private bool _postBattlePhase;

	[Serialize]
	private readonly Dictionary<int, Ship> _playersBuildPhaseShips = new Dictionary<int, Ship>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new BuildBattleModeRules Rules => GameApp.Rules.BuildBattleMode;

	/// <summary>
	/// Gets the BuildBattleGameModeManager for the current game.
	/// </summary>
	public new BuildBattleGameModeManager GameMode => (BuildBattleGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new BuildBattleInit Init => GameMode.Init;

	/// <summary>
	/// Gets a collection of all the capture points.
	/// </summary>
	public IReadOnlyList<BuildBattleCapturePoint> CapturePoints => _capturePoints;

	/// <summary>
	/// Gets a collection of all the spawn points.
	/// </summary>
	public IReadOnlyList<BuildBattleBuildArea> BuildAreas => _buildAreas;

	/// <summary>
	/// Gets the build phase ship for each player.
	/// </summary>
	public Dictionary<int, Ship> PlayersBuildPhaseShips => _playersBuildPhaseShips;

	/// <summary>
	/// Gets the whether all players are ready and we're counting down to the beginning of the battle round.
	/// </summary>
	[Serialize]
	public bool IsPreBattleCountdown { get; private set; }

	/// <summary>
	/// Gets the amount of time remaining in the phase.
	/// </summary>
	public Time PhaseTimeRemaining => Mathx.Max(_timeToNextPhase, 0f);

	/// <summary>
	/// Creates a new BuildBattleSimModeManager for the specified SimRoot.
	/// </summary>
	public BuildBattleSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Reads a new BuildBattleSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BuildBattleSimModeManager(GenericSerialReader reader)
		: base(reader)
	{
		InitBuildBattleMap(initDoodads: false);
		for (int i = 0; i < _capturePoints.Count; i++)
		{
			reader.ReadContentFromPath($"CapturePoints/{i}", _capturePoints[i]);
		}
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_timeToNextPhase.GetIntegrityHash(iHash);
		_timeToNextCapturePointIncome.GetIntegrityHash(iHash);
		_postBattlePhase.GetIntegrityHash(iHash);
		_capturePoints.Count.GetIntegrityHash(iHash);
		foreach (BuildBattleCapturePoint cp in _capturePoints)
		{
			cp.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		InitBuildBattleMap(initDoodads: true);
		base.InitSimRoot();
		Sim.ClockScale = new MPValue<float>(1f);
		Sim.Clock.ScaleFactor = 1f;
		List<Ship> ships = new List<Ship>();
		for (int playerIndex = 0; playerIndex < Init.MPPlayers.Count; playerIndex++)
		{
			if (!Init.MPPlayers[playerIndex].IsObserver)
			{
				BuildBattleBuildArea sp = GetBuildAreaForPlayer(playerIndex);
				Vector2 spawnPos = sp.Circle.Center;
				ships.Add(SpawnInitialShip(Rules.ShipRules, Strings.GetText("Misc/DefaultShipName"), playerIndex, spawnPos));
			}
		}
		PositionBuildShips(ships);
		_timeToNextPhase = Init.GetBuildTotalTime(GameMode.CurrentRoundNumber);
		_timeToNextCapturePointIncome = Rules.CapturePointIncomeInterval;
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic at a fixed rate after the simulation updates.
	/// </summary>
	public override void FixedUpdate()
	{
		if (GameMode.IsBattleEnded)
		{
			return;
		}
		_timeToNextPhase -= Sim.FixedUpdater.Interval;
		if (!GameMode.IsBuildPhase)
		{
			if (_postBattlePhase)
			{
				if (_timeToNextPhase <= Time.Zero)
				{
					GameMode.AdvancePhase();
					_postBattlePhase = false;
					ResetCapturePoints();
				}
				return;
			}
			base.FixedUpdate();
			UpdateMoneyForPlayers();
			if (IsBattlePhaseOver(out var winningTeam))
			{
				GameMode.AddVictoryPoint(winningTeam);
				if (!GameMode.IsBattleEnded)
				{
					_postBattlePhase = true;
					GameMode.PostBattlePhase(winningTeam);
					_timeToNextPhase = 5f * Sim.ClockScale.Confirmed;
				}
			}
			_timeToNextCapturePointIncome -= Sim.FixedUpdater.Interval;
			if (!(_timeToNextCapturePointIncome <= Time.Zero))
			{
				return;
			}
			foreach (BuildBattleCapturePoint cp in _capturePoints)
			{
				if (cp.Team != -1)
				{
					GameMode.AddTeamIncome(cp.Team, Init.CapturePointIncome);
				}
			}
			_timeToNextCapturePointIncome += Rules.CapturePointIncomeInterval;
		}
		else
		{
			UpdatePerimeterCircle();
			RestockShipsToCapacity(ignoreManualReceiveToggles: true);
			Sim.Nuggets.Clear();
			UpdateMoneyForPlayers();
			ContainShipsToBuildCircle();
			if (!IsPreBattleCountdown && GameMode.AllPlayersReady)
			{
				IsPreBattleCountdown = true;
				_timeToNextPhase = 5.9f;
			}
			if (_timeToNextPhase <= Time.Zero && !Sim.Ships.IsDoingLocalJump)
			{
				IsPreBattleCountdown = false;
				GameMode.AdvancePhase();
			}
		}
	}

	/// <summary>
	/// Returns the chance (between 0 and 1) that a resource nugget should be dropped.
	/// </summary>
	public override float GetNuggetDropChance(ResourceRules rr, NuggetDropSource dropSource, float salvageFraction, bool isPlayer, Ship? sourceShip)
	{
		if (GameMode.IsBuildPhase)
		{
			return 0f;
		}
		return base.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer, sourceShip);
	}

	/// <summary>
	/// Prevents player ships from leaving their spawn point.
	/// </summary>
	public void ContainShipsToBuildCircle()
	{
		foreach (Ship ship in Sim.Ships)
		{
			BuildBattleBuildArea sp = GetBuildAreaForPlayer(ship.Metadata.PlayerIndex);
			if (sp != null && !sp.Circle.Contains(ship.DetWorldBoundingCircle))
			{
				Vector2 v = ship.DetWorldCenter;
				Circle circle = sp.Circle;
				Vector2 delta = v - circle.Center;
				Vector2 v2 = delta.Normalize() * (sp.Circle.Radius - ship.WorldBoundingRadius);
				circle = sp.Circle;
				ship.WorldCenter = v2 + circle.Center;
				ship.Physics.PhysicsWrapper.LinearVelocity = Vector2.Zero;
			}
		}
	}

	/// <summary>
	/// Positions all player ships in the battle arena and moves their camera to follow their own ship.
	/// </summary>
	public void PositionShipsAndCamerasForBattle()
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		ships.AddRange(Sim.Ships.Where((Ship s) => s.Metadata.PlayerIndex >= 0));
		Dictionary<int, List<Ship>> teams = new Dictionary<int, List<Ship>>();
		foreach (Ship ship in ships)
		{
			int player = ship.Metadata.PlayerIndex;
			int team = Game.GetPlayerState(player, deterministic: true).Team;
			if (!teams.TryGetValue(team, out var teamShips))
			{
				teams.Add(team, teamShips = new List<Ship>());
			}
			teamShips.Add(ship);
		}
		List<int> randomPositions = new List<int>();
		for (int i = 0; i < GameMode.Teams.Count; i++)
		{
			randomPositions.Add(i);
		}
		Sim.Rand.RandomizeOrder(randomPositions);
		foreach (List<Ship> teamShips2 in from kvp in teams
			orderby kvp.Key
			select kvp.Value)
		{
			Angle angle = (float)Angle.ThreeSixty / (float)GameMode.Teams.Count * (float)randomPositions[0];
			Vector2 spawnPos = new Vector2(0f - Init.FleetDistance, 0f).RotateAroundOrigin(angle);
			PvpSimModeManager.PositionShipsInPattern(teamShips2, Rules.SpawnPatterns, angle, spawnPos, Rules.DistBetweenPlayersOnTeam, out var _);
			randomPositions.RemoveAt(0);
		}
		foreach (Ship ship2 in ships)
		{
			using TempList<Ship> junkShips = TempList<Ship>.Alloc();
			Sim.Ships.DetFindIntersectingWith(ship2.DetWorldBoundingCircle, junkShips, approximate: true, null, (Ship s) => s.IsJunk && s != ship2);
			foreach (Ship junkShip in junkShips)
			{
				Sim.Ships.Remove(junkShip, dispose: true, handleLostShip: false);
			}
			foreach (Thruster t in ship2.Thrusters)
			{
				t.ActivationLevel = 0f;
				t.ActivationRecoveryLevel = 0f;
			}
			if (ship2.Metadata.PlayerIndex != Game.LocalPlayerIndex && ship2.Metadata.PlayerIndex != Game.LocalPlayerIndex + 100)
			{
				continue;
			}
			Sim.Camera.WorldLocation = ship2.WorldCenter;
			Sim.Camera.ViewController.ZoomToFit(new Vector2(ship2.WorldBoundingRadius * 2f));
			Sim.AddOneTimePreDrawCallback(delegate
			{
				if (ship2.ExistsInSim(Sim))
				{
					ship2.Renderer.AnimateFtlJumpIn(ship2.TransformRotationToWorld(ship2.FlightDirection));
				}
			});
			Sim.PlayerInput.SelectSingleShip(ship2);
		}
	}

	/// <summary>
	/// Restocks player ships to their designated capacity as their players funds allow, and adjusts the players money to match.
	/// </summary>
	public void RestockShipsToCapacity(bool ignoreManualReceiveToggles)
	{
		using TempList<ResourceRules> resources = TempList<ResourceRules>.Alloc(GameApp.Rules.Resources);
		resources.Sort((ResourceRules resourceRules2, ResourceRules resourceRules) => resourceRules.BuyPrice.CompareTo(resourceRules2.BuyPrice));
		foreach (Ship ship in Sim.Ships.HumanPlayerShips)
		{
			int availableMoneyForResources = GameMode.PlayerTotalMoneyEarned[ship.Metadata.PlayerIndex] - (ship.BasePhysicalValue + ship.Crew.TotalMoneyValue);
			foreach (FlexResourceGrid grid in FlexResourceGrid.GetAllOnShip(ship))
			{
				foreach (FlexResourceGrid.ResourceTile tile in grid)
				{
					if (tile.ResourceType != tile.PreferredResourceType.Confirmed)
					{
						tile.SetResources(0, default);
					}
				}
			}
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable)
				{
					int curResources = ship.Resources.GetResourceTotal(rr.ID);
					int curCapacity = ship.Resources.GetCapacityTotal(rr.ID, includeImplicit: false, includeUntyped: false);
					int maxAffordable = availableMoneyForResources / rr.BuyPrice;
					int desired = Mathx.Min(curResources, Mathx.Min(curCapacity, maxAffordable));
					if (desired < curResources)
					{
						ship.Resources.RemoveResources(rr.ID, curResources - desired);
					}
					availableMoneyForResources -= desired * rr.BuyPrice;
				}
			}
			foreach (ResourceRules rr2 in resources)
			{
				if (rr2.IsStackable)
				{
					int curResources2 = ship.Resources.GetResourceTotal(rr2.ID);
					int desired2 = ship.Resources.GetCapacityTotal(rr2.ID, includeImplicit: false, includeUntyped: false);
					int maxAffordable2 = availableMoneyForResources / rr2.BuyPrice;
					int delta = Mathx.Min(desired2 - curResources2, maxAffordable2);
					if (delta > 0)
					{
						ship.Resources.AddResources(rr2.ID, delta, ignoreManualReceiveToggles);
					}
					availableMoneyForResources -= delta * rr2.BuyPrice;
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship is legal for removal from the game.
	/// </summary>
	public override bool AllowCullShip(Ship ship)
	{
		if (GameMode.IsBuildPhase && PlayersBuildPhaseShips.ContainsValue(ship))
		{
			return false;
		}
		return base.AllowCullShip(ship);
	}

	/// <summary>
	/// Returns whether the specified team has unlimited sight.
	/// </summary>
	public override bool TeamHasUnlimitedSightRange(int team)
	{
		if (GameMode.IsBuildPhase || (!_postBattlePhase && Init.FogOfWar && !IsTeamDefeatedInBattle(team)))
		{
			return TeamSeesHiddenObjects(team);
		}
		return true;
	}

	/// <summary>
	/// Updates the shrinking perimeter circle.
	/// </summary>
	public override void UpdatePerimeterCircle()
	{
		if (GameMode.IsBuildPhase)
		{
			_circleRadiusFactor.Set(1f);
		}
		else
		{
			_circleRadiusFactor.Update(Mathx.Max(_timeToNextPhase / Init.GetBattleTotalTime, 0f));
		}
	}

	/// <summary>
	/// Returns the current perimeter circle.
	/// </summary>
	protected override Circle GetPerimeterCircle(bool deterministic)
	{
		Circle ret = InitialPerimeter.Value;
		if (!GameMode.IsBuildPhase)
		{
			ret.Radius = Init.PerimeterDistance;
		}
		if (Init.ShrinkingPerimeter)
		{
			if (deterministic)
			{
				if (!GameMode.IsBuildPhase)
				{
					ret.Radius *= PhaseTimeRemaining / Init.GetBattleTotalTime;
				}
			}
			else
			{
				ret.Radius *= _circleRadiusFactor.Lerp(Sim.FixedUpdater.TValue);
			}
		}
		return ret;
	}

	/// <summary>
	/// Resets all capture points progress to zero.
	/// </summary>
	public void ResetCapturePoints()
	{
		foreach (BuildBattleCapturePoint cp in _capturePoints)
		{
			cp.Reset();
		}
	}

	/// <summary>
	/// Sets the phase timer to the appropriate value depending upon whether we're in the build or battle phase.
	/// </summary>
	public void SetNewPhaseTime()
	{
		_timeToNextPhase = (GameMode.IsBuildPhase ? Init.GetBuildTotalTime(GameMode.CurrentRoundNumber) : Init.GetBattleTotalTime);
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
		if (ship.IsSelfDestructing)
		{
			return ConstructionLegality.IllegalSelfDestructing;
		}
		if (ship.IsJunk)
		{
			return ConstructionLegality.IllegalUnknown;
		}
		if (!GameMode.IsBuildPhase || GameMode.IsPlayerReady(ship.Metadata.PlayerIndex))
		{
			return ConstructionLegality.IllegalInCombat;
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
		if (!GameMode.IsBuildPhase)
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
		return true;
	}

	/// <summary>
	/// Returns whether it should be possible to remove crew from the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowRemoveCrew(Ship ship, bool automatic, out bool givesRefund)
	{
		givesRefund = true;
		return true;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited radar.
	/// </summary>
	public override bool TeamHasUnlimitedRadar(int team)
	{
		if (GameMode.IsBuildPhase)
		{
			return TeamHasUnlimitedSightRange(team);
		}
		return true;
	}

	/// <summary>
	/// Fills the specified collection with any custom sight circles for the specified team.
	/// </summary>
	public override void GetCustomSightCircles(int team, ICollection<(Circle, object)> sightCircles)
	{
		if (!GameMode.IsBuildPhase)
		{
			return;
		}
		foreach (BuildBattleBuildArea sp in _buildAreas)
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
		if (GameMode.IsBuildPhase)
		{
			yield break;
		}
		if (InitialPerimeter.HasValue)
		{
			yield return GetPerimeterCircle(deterministic: false).BoundingRect.RotateAroundCenter(minimapRot);
		}
		foreach (BuildBattleCapturePoint cp in _capturePoints)
		{
			yield return cp.Circle.BoundingRect.RotateAroundCenter(minimapRot);
		}
	}

	/// <summary>
	/// Draws any mode-specific game objects onto the minimap in world space.
	/// </summary>
	public override void DrawMinimapObjects(Color colorScale, RotRect viewRect, float pixelScale, RotRect minimapWorldBounds)
	{
		base.DrawMinimapObjects(colorScale, viewRect, pixelScale, minimapWorldBounds);
		foreach (BuildBattleCapturePoint cp in _capturePoints)
		{
			cp.DrawForMinimap(pixelScale);
		}
		if (!GameMode.IsBuildPhase)
		{
			return;
		}
		foreach (BuildBattleBuildArea sp in _buildAreas)
		{
			sp.DrawForMinimap(pixelScale);
		}
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public override void OnPlayerForfeited(int playerIndex)
	{
		if (!GameMode.IsBuildPhase)
		{
			base.OnPlayerForfeited(playerIndex);
			if (Init.AIControlledBattles)
			{
				foreach (Ship ship in Sim.Ships.AllShips.Where((Ship s) => s.Metadata.PlayerIndex == playerIndex + 100))
				{
					ship.Crew.DeleteAllAssigned();
					ship.Metadata.PlayerIndex = -3;
				}
			}
		}
		else
		{
			IReadOnlyList<Ship> ships = Sim.Ships.GetShipsForPlayer(playerIndex);
			for (int i = ships.Count - 1; i >= 0; i--)
			{
				Sim.Ships.Remove(ships[i], dispose: true, handleLostShip: false);
			}
		}
		if (_playersBuildPhaseShips.Remove(playerIndex, out Ship bps) && !bps.IsDisposed)
		{
			bps.Dispose();
		}
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public override int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		if (GameMode.IsBuildPhase)
		{
			updateCrewAllegiance = null;
			return originalShip?.Metadata.PlayerIndex ?? ship.Metadata.PlayerIndex;
		}
		return base.GetAllegianceForReducedShip(ship, originalShip, out updateCrewAllegiance);
	}

	/// <summary>
	/// Returns the total cost to spawn the resources for the specified part.
	/// </summary>
	public override int GetSpawnedResourceCost(PartRules part, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return part.GetStoredResourcesCost(getToggleMode);
	}

	/// <summary>
	/// Returns the total cost to spawn the specified type of resource in a flex storage tile.
	/// </summary>
	public override int GetSpawnedFlexResourceCost(ResourceRules resourceType)
	{
		return resourceType.BuyPrice * resourceType.MaxStackSize;
	}

	/// <summary>
	/// Returns whether the specified ship is invulnerable.
	/// </summary>
	public override bool IsInvulnerable(Ship ship)
	{
		return GameMode.IsBuildPhase;
	}

	/// <summary>
	/// Returns the spawn point to use for the specified player.
	/// </summary>
	public BuildBattleBuildArea? GetBuildAreaForPlayer(int playerIndex)
	{
		if (playerIndex < 0)
		{
			return null;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
		return _buildAreas.FirstOrDefault((BuildBattleBuildArea sp) => sp.Team == team);
	}

	/// <summary>
	/// Positions the build ships in the appropriate build area for their team and spaces them apart if necessary.
	/// </summary>
	public void PositionBuildShips(List<Ship> ships)
	{
		Dictionary<int, List<Ship>> teams = new Dictionary<int, List<Ship>>();
		foreach (Ship ship in ships)
		{
			int player = ship.Metadata.PlayerIndex;
			int team = Game.GetPlayerState(player, deterministic: true).Team;
			if (!teams.TryGetValue(team, out var teamShips))
			{
				teams.Add(team, teamShips = new List<Ship>());
			}
			teamShips.Add(ship);
		}
		foreach (List<Ship> teamShips2 in from kvp in teams
			orderby kvp.Key
			select kvp.Value)
		{
			if (teamShips2.Count > 1)
			{
				for (int i = 0; i < teamShips2.Count; i++)
				{
					Angle angle = (float)Angle.ThreeSixty / (float)teamShips2.Count * (float)i;
					Vector2 spawnPos = new Vector2((0f - _buildAreas[0].Circle.Radius) * 0.5f, 0f).RotateAroundOrigin(angle);
					Circle circle = GetBuildAreaForPlayer(teamShips2[i].Metadata.PlayerIndex).Circle;
					spawnPos += circle.Center;
					teamShips2[i].WorldCenter = spawnPos;
				}
			}
		}
	}

	/// <summary>
	/// If the local player has default roles saved, applies them to their build ship.
	/// </summary>
	public void ApplyDefaultRolesToBuildShip()
	{
		if (Settings.DefaultRoles == null)
		{
			return;
		}
		Ship ship = PlayersBuildPhaseShips[Game.LocalPlayerIndex];
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(ship);
		rui.AddRoles(Settings.DefaultRoles, App.Rand, replaceExisting: true);
		ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
	}

	/// <summary>
	/// Returns all of the objects that should be used to calculate the perimeter of death.
	/// </summary>
	protected override IEnumerable<Circle> GetPerimeterDistanceObjects()
	{
		foreach (BuildBattleCapturePoint cp in CapturePoints)
		{
			yield return cp.Circle;
		}
	}

	/// <summary>
	/// Spawns and returns the initial build ship for the supplied player.
	/// </summary>
	private Ship SpawnInitialShip(ID<ShipRules> rulesID, string shipName, int playerIndex, Vector2 location)
	{
		ShipRules shipRules = GameApp.Rules.GetShipRules(rulesID);
		Ship ship = new Ship(shipRules, shipName, playerIndex);
		ship.Location = location;
		_playersBuildPhaseShips[playerIndex] = ship;
		Sim.Ships.Add(ship);
		if (playerIndex == Game.LocalPlayerIndex && Settings.DefaultRoles != null)
		{
			Sim.AddOneTimePreDrawCallback(delegate
			{
				using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(ship);
				roleUpdateInfo.AddRoles(Settings.DefaultRoles, App.Rand, replaceExisting: true);
				ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
			});
		}
		return ship;
	}

	/// <summary>
	/// Initializes the build battle map.
	/// </summary>
	private void InitBuildBattleMap(bool initDoodads)
	{
		FastRand mapRand = new FastRand(Init.RandSeed);
		int nameIndex = 0;
		BuildAreaRules baRules = Rules.BuildAreaRules;
		foreach (var buildAreaLocation in GetBuildAreaLocations(mapRand, GameMode.Teams))
		{
			Vector2 loc = buildAreaLocation.Location;
			int team = buildAreaLocation.Team;
			BuildBattleBuildArea teamBuildArea = new BuildBattleBuildArea(baRules, loc, loc.DirectionTo(in Vector2.Zero), team);
			_buildAreas.Add(teamBuildArea);
			Sim.Components.Add(teamBuildArea);
		}
		CapturePointRules cpRules = Rules.CapturePointRules;
		Vector2 center = Vector2.Zero;
		BuildBattleCapturePoint centralCapturePoint = new BuildBattleCapturePoint(cpRules, center, -1, Init, nameIndex++);
		_capturePoints.Add(centralCapturePoint);
		Sim.Components.Add(centralCapturePoint);
		if (!initDoodads)
		{
			return;
		}
		DoodadRules dr = GameApp.Rules.GetDoodadRules(Rules.BuildAreaRules.TargetingAsteroidRules);
		List<(Vector2, Direction)> setLocations = GetBuildAreaAsteroidLocations(mapRand, Rules.BuildAreaRules.TargetingAsteroidDistance);
		ulong seed = mapRand.UInt64();
		foreach (var (loc2, rot) in setLocations)
		{
			using TempFastRand rand = TempFastRand.Alloc(seed);
			dr.SpawnAt(Sim, loc2, rot, rand, null, null, null, loadInstantly: true);
		}
	}

	/// <summary>
	/// Returns the locations for all of the build areas.
	/// </summary>
	private static List<(Vector2 Location, int Team)> GetBuildAreaLocations(Rand rand, ReadOnlyCollection<int> teams)
	{
		List<(Vector2, int)> ret = new List<(Vector2, int)>();
		Vector2 loc = new Circle(in Vector2.Zero, 10000f).FindPointAtDirection(rand.Direction());
		Angle a = (float)Angle.ThreeSixty / (float)teams.Count;
		for (int i = 0; i < teams.Count; i++)
		{
			ret.Add((loc.RotateAroundOrigin((float)a * (float)i), teams[i]));
		}
		return ret;
	}

	/// <summary>
	/// Returns the locations and rotations for the targeting asteroids assigned to each for each build area.
	/// </summary>
	private List<(Vector2 Loc, Direction Rot)> GetBuildAreaAsteroidLocations(Rand rand, float distance)
	{
		List<(Vector2, Direction)> ret = new List<(Vector2, Direction)>();
		for (int i = 0; i < _buildAreas.Count; i++)
		{
			Vector2 loc = Vector2.FromAngle(rand.Direction()) * distance + _buildAreas[i].Location;
			ret.Add((loc, rand.Direction()));
		}
		return ret;
	}

	/// <summary>
	/// Fills the specified dictionary with any additional tag locs that should be considered when spawning game objects.
	/// </summary>
	protected override void GetExtraTagLocs(Dictionary<ID<SimObjectSpawner>, List<Circle>> extraTagLocs)
	{
		base.GetExtraTagLocs(extraTagLocs);
		List<Circle> capturePoints = new List<Circle>();
		extraTagLocs.Add(new ID<SimObjectSpawner>("capture_point"), capturePoints);
		foreach (BuildBattleCapturePoint cp in _capturePoints)
		{
			capturePoints.Add(cp.Circle);
		}
		List<Circle> shipTagsList = new List<Circle>();
		extraTagLocs.Add(new ID<SimObjectSpawner>("spawn_point"), shipTagsList);
		foreach (int team in GameMode.Teams)
		{
			Angle angle = (float)Angle.ThreeSixty / (float)GameMode.Teams.Count * (float)team;
			Vector2 spawnPos = new Vector2(0f - Init.FleetDistance, 0f).RotateAroundOrigin(angle);
			Circle spawnCircle = new Circle(spawnPos.X, spawnPos.Y, 0f);
			shipTagsList.Add(spawnCircle);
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
			foreach (BuildBattleCapturePoint cp in _capturePoints)
			{
				Rect b = cp.Circle.BoundingRect;
				totalBounds = (totalBounds.HasValue ? new Rect?(Rect.BoundRects(totalBounds.Value, in b)) : new Rect?(b));
			}
			foreach (BuildBattleBuildArea sp in _buildAreas)
			{
				Rect b2 = sp.Circle.BoundingRect;
				totalBounds = (totalBounds.HasValue ? new Rect?(Rect.BoundRects(totalBounds.Value, in b2)) : new Rect?(b2));
			}
		}
		else
		{
			totalBounds = GetBuildAreaForPlayer(Game.LocalPlayerIndex)?.Circle.BoundingRect;
		}
		if (totalBounds.HasValue)
		{
			Sim.Camera.WorldLocation = totalBounds.Value.Center;
			Sim.Camera.ViewController.ZoomToFit(Vector2.Zero, instant: true);
		}
	}

	/// <summary>
	/// Adjusts players money totals.
	/// </summary>
	private void UpdateMoneyForPlayers()
	{
		foreach (int playerIndex in GameMode.Players)
		{
			PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: true);
			if (ps.Team != -5)
			{
				ps.Money = GameMode.PlayerTotalMoneyEarned[playerIndex] - PlayersBuildPhaseShips[playerIndex].TotalPhysicalValue;
			}
		}
	}

	/// <summary>
	/// Returns true if only one team has living ships remaining.
	/// </summary>
	private bool IsBattlePhaseOver(out int winningTeam)
	{
		int teamsLeft = 0;
		int survivors = int.MaxValue;
		foreach (int team in GameMode.Teams)
		{
			if (!IsTeamDefeatedInBattle(team))
			{
				teamsLeft++;
				survivors = team;
			}
		}
		switch (teamsLeft)
		{
		case 1:
			winningTeam = survivors;
			return true;
		case 0:
			winningTeam = int.MaxValue;
			return true;
		default:
			winningTeam = int.MaxValue;
			return false;
		}
	}

	/// <summary>
	/// Returns true if the specified team has no living ships.
	/// </summary>
	private bool IsTeamDefeatedInBattle(int team)
	{
		if (!Sim.Ships.Any((Ship s) => s.Metadata.Team == team && s.IsSignificant))
		{
			return !Sim.Ships.IsDoingLocalJump;
		}
		return false;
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
	/// Spawns the ships for the specified player.
	/// </summary>
	protected override void SpawnPlayer(int playerIndex, bool setControlGroups, bool addToSim = true, List<Ship>? ships = null)
	{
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
		return "BuildBattleMode";
	}
}
