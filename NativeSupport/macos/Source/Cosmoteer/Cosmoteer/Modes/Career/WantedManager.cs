using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Manages and tracks the player's "wanted" state.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class WantedManager : CareerSimComponent
{
	/// <summary>
	/// Stores information about a single wanted ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class WantedInfo
	{
		[Serialize]
		public readonly Ship Ship;

		[Serialize]
		public Vector2 LastKnownLocation;

		[Serialize(Optional = true)]
		public Time? LastSeenTime;

		[Serialize(Optional = true)]
		public bool IsSearching;

		/// <summary>
		/// Creates a new WantedInfo for the specified ship.
		/// </summary>
		public WantedInfo(Ship ship)
		{
			Ship = ship;
		}

		/// <summary>
		/// Gets the integrity hash for the trade routes and ships.
		/// </summary>
		public void GetIntegrityHash(IntegrityHash iHash)
		{
			Ship.UniqueID.GetIntegrityHash(iHash);
			LastKnownLocation.GetIntegrityHash(iHash);
			LastSeenTime.GetValueOrDefault().GetIntegrityHash(iHash);
			IsSearching.GetIntegrityHash(iHash);
		}
	}

	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly SortedDictionary<ID<FactionRules>, List<WantedInfo>> _wantedShips = new SortedDictionary<ID<FactionRules>, List<WantedInfo>>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly SortedDictionary<ID<FactionRules>, List<ObjectID>> _policeShips = new SortedDictionary<ID<FactionRules>, List<ObjectID>>();

	private int _asyncPoliceSpawns;

	/// <summary>
	/// Gets whether the local player is currently wanted by at least one faction.
	/// </summary>
	public bool IsLocalPlayerWanted => _wantedShips.Count > 0;

	/// <summary>
	/// Creates a new CareerSimComponent.
	/// </summary>
	public WantedManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = 23;
	}

	/// <summary>
	/// Gets the integrity hash for the trade routes and ships.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_wantedShips.Count.GetIntegrityHash(iHash);
		ID<FactionRules> key;
		foreach (KeyValuePair<ID<FactionRules>, List<WantedInfo>> wantedShip in _wantedShips)
		{
			wantedShip.Deconstruct(out key, out var value);
			ID<FactionRules> faction = key;
			List<WantedInfo> infos = value;
			faction.GetIntegrityHash(iHash);
			infos.Count.GetIntegrityHash(iHash);
			foreach (WantedInfo info in infos)
			{
				info.GetIntegrityHash(iHash);
			}
		}
		_policeShips.Count.GetIntegrityHash(iHash);
		foreach (KeyValuePair<ID<FactionRules>, List<ObjectID>> policeShip in _policeShips)
		{
			policeShip.Deconstruct(out key, out var value2);
			ID<FactionRules> faction2 = key;
			List<ObjectID> shipIDs = value2;
			faction2.GetIntegrityHash(iHash);
			shipIDs.Count.GetIntegrityHash(iHash);
			foreach (ObjectID item in shipIDs)
			{
				item.GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Called when war is triggered
	/// </summary>
	public void WarTriggeredByPlayer(Ship hitShip)
	{
		if (hitShip.Metadata.PlayerIndex == -1)
		{
			ID<FactionRules>? controllingFaction = Sim.MapNode.ControllingFaction;
			if (controllingFaction.HasValue && !_wantedShips.ContainsKey(controllingFaction.Value))
			{
				_wantedShips.Add(controllingFaction.Value, new List<WantedInfo>());
			}
		}
		else
		{
			FactionRules fr = FactionRules.GetFaction(hitShip.Metadata.PlayerIndex);
			if (fr != null && !_wantedShips.ContainsKey(fr.ID))
			{
				_wantedShips.Add(fr.ID, new List<WantedInfo>());
			}
		}
	}

	/// <summary>
	/// Makes all players not wanted by a specific faction team.
	/// </summary>
	public void RemoveFactionFromWanting(ID<FactionRules> factionID)
	{
		_wantedShips.Remove(factionID);
		foreach (Ship factionShip in Sim.Ships.Where((Ship s) =>
		{
			FactionRules faction = FactionRules.GetFaction(s.Metadata.Team);
			return faction != null && faction.ID == factionID;
		}))
		{
			SimMode.ClearAggressivePlayerActsToAndFromShip(factionShip);
		}
	}

	/// <summary>
	/// Returns whether the player is wanted by a team.
	/// </summary>
	public bool IsPlayerWantedBy(int player, int wantedByPlayerIndex)
	{
		if (GameMode.IsHumanPlayerIndex(player))
		{
			FactionRules fr = FactionRules.GetFaction(wantedByPlayerIndex);
			if (fr != null)
			{
				return _wantedShips.ContainsKey(fr.ID);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the proportional amount of time remaining until the local player will no longer be wanted, relative to the total wanted time.
	/// </summary>
	public float GetLocalPlayerWantedTimeFractionRemaining()
	{
		Time longestRemaining = Time.Zero;
		Time longestRemainingDuration = Time.Zero;
		foreach (var (wantedBy, list2) in _wantedShips)
		{
			foreach (WantedInfo info in list2)
			{
				Time? lastSeenTime = info.LastSeenTime;
				if (lastSeenTime.HasValue)
				{
					Time lastSeenTime2 = lastSeenTime.GetValueOrDefault();
					Time duration = GetWantedDuration(wantedBy);
					Time endTime = lastSeenTime2 + duration;
					Time remaining = endTime - Sim.LogicalTime;
					if (remaining > longestRemaining)
					{
						longestRemaining = remaining;
						longestRemainingDuration = duration;
					}
					continue;
				}
				return 1f;
			}
		}
		if (longestRemaining > Time.Zero)
		{
			return longestRemaining / longestRemainingDuration;
		}
		return 0f;
	}

	/// <summary>
	/// Gets the total duration of a wanted search by the specified faction.
	/// </summary>
	public Time GetWantedDuration(ID<FactionRules> wantedBy)
	{
		FactionRules fr = GameApp.Rules.GetFactionRules(wantedBy);
		float factor = GameMode.GetCurrentReputationTitle(fr.ID).WantedDurationFactor;
		return (float)Rules.Wanted.SearchingExpireTime * factor;
	}

	/// <summary>
	/// Returns the wanted search area that is closest to the specified location and wanted by the specified player,
	/// or null if there are none within aggro range.
	/// </summary>
	public Circle? GetClosestWantedSearchArea(int wantedBy, Vector2 loc)
	{
		FactionRules fr = FactionRules.GetFaction(wantedBy);
		if (fr == null)
		{
			return null;
		}
		return GetClosestWantedSearchArea(fr.ID, loc);
	}

	/// <summary>
	/// Returns the wanted search area that is closest to the specified location and wanted by the specified faction,
	/// or null if there are none within aggro range.
	/// </summary>
	public Circle? GetClosestWantedSearchArea(ID<FactionRules> wantedBy, Vector2 loc)
	{
		FactionRules fr = GameApp.Rules.GetFactionRules(wantedBy);
		ReputationTitleRules rtr = GameMode.GetCurrentReputationTitle(fr.ID);
		WantedInfo closest = null;
		if (_wantedShips.TryGetValue(wantedBy, out List<WantedInfo> list))
		{
			float closestSqrDist = Rules.Wanted.AggroRadius.Squared();
			foreach (WantedInfo info in list)
			{
				float dd = info.LastKnownLocation.DistanceSquaredTo(in loc);
				if (dd < closestSqrDist)
				{
					closest = info;
					closestSqrDist = dd;
				}
			}
		}
		if (closest != null)
		{
			float searchRadius = (closest.IsSearching ? (Rules.Wanted.SearchRadius * rtr.WantedSearchRadiusFactor) : 0f);
			return new Circle(in closest.LastKnownLocation, searchRadius);
		}
		return null;
	}

	/// <summary>
	/// Switches the specified last-known location to searching mode.
	/// </summary>
	public void SwitchToSearching(int wantedBy, Vector2 lastKnownLoc)
	{
		FactionRules fr = FactionRules.GetFaction(wantedBy);
		if (fr != null)
		{
			SwitchToSearching(fr.ID, lastKnownLoc);
		}
	}

	/// <summary>
	/// Switches the specified last-known location to searching mode.
	/// </summary>
	public void SwitchToSearching(ID<FactionRules> wantedBy, Vector2 lastKnownLoc)
	{
		if (!_wantedShips.TryGetValue(wantedBy, out List<WantedInfo> list))
		{
			return;
		}
		foreach (WantedInfo info in list)
		{
			if (info.LastKnownLocation == lastKnownLoc)
			{
				info.IsSearching = true;
			}
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		ID<FactionRules> key;
		List<WantedInfo> value;
		if (_wantedShips.Count > 0)
		{
			using TempList<Ship> humanShips = TempList<Ship>.Alloc(Sim.Ships.HumanPlayerShips);
			TempList<ID<FactionRules>> toRemove = null;
			foreach (KeyValuePair<ID<FactionRules>, List<WantedInfo>> wantedShip in _wantedShips)
			{
				wantedShip.Deconstruct(out key, out value);
				ID<FactionRules> wantedBy = key;
				List<WantedInfo> list = value;
				for (int i = list.Count - 1; i >= 0; i--)
				{
					WantedInfo info = list[i];
					if (!info.Ship.ExistsInSim(Sim) || !info.Ship.IsHumanPlayerShip)
					{
						WantedInfo wantedInfo = info;
						Time valueOrDefault = wantedInfo.LastSeenTime.GetValueOrDefault();
						if (!wantedInfo.LastSeenTime.HasValue)
						{
							valueOrDefault = Sim.LogicalTime;
							wantedInfo.LastSeenTime = valueOrDefault;
						}
					}
					Time? lastSeenTime = info.LastSeenTime;
					if (lastSeenTime.HasValue)
					{
						Time lastSeentime = lastSeenTime.GetValueOrDefault();
						if (Sim.LogicalTime > lastSeentime + GetWantedDuration(wantedBy))
						{
							list.RemoveAt(i);
						}
					}
				}
				foreach (Ship ship in humanShips)
				{
					CreateOrUpdateWantedInfo(wantedBy, ship);
				}
				if (list.Count == 0)
				{
					if (toRemove == null)
					{
						toRemove = TempList<ID<FactionRules>>.Alloc();
					}
					toRemove.Add(wantedBy);
				}
			}
			if (toRemove != null)
			{
				foreach (ID<FactionRules> key2 in toRemove)
				{
					_wantedShips.Remove(key2);
				}
				toRemove.Dispose();
			}
		}
		if (_policeShips.Count > 0)
		{
			TempList<ID<FactionRules>> toRemove2 = null;
			foreach (ID<FactionRules> faction in _policeShips.Keys)
			{
				if (!_wantedShips.ContainsKey(faction))
				{
					if (toRemove2 == null)
					{
						toRemove2 = TempList<ID<FactionRules>>.Alloc();
					}
					toRemove2.Add(faction);
				}
			}
			if (toRemove2 != null)
			{
				foreach (ID<FactionRules> faction2 in toRemove2)
				{
					_policeShips.Remove(faction2);
				}
				toRemove2.Dispose();
			}
		}
		foreach (KeyValuePair<ID<FactionRules>, List<WantedInfo>> wantedShip2 in _wantedShips)
		{
			wantedShip2.Deconstruct(out key, out value);
			ID<FactionRules> faction3 = key;
			List<WantedInfo> wantedList = value;
			if (wantedList.Count != 0)
			{
				if (!_policeShips.TryGetValue(faction3, out List<ObjectID> policeList))
				{
					_policeShips.Add(faction3, policeList = new List<ObjectID>());
				}
				int desiredPoliceCount = GameMode.GetCurrentReputationTitle(faction3).WantedPoliceCount;
				while (policeList.Count + _asyncPoliceSpawns < desiredPoliceCount)
				{
					Vector2 nearLoc = Rand.SelectElement(wantedList).LastKnownLocation;
					ObjectID policeID = SpawnPoliceShipNear(faction3, nearLoc);
					policeList.Add(policeID);
				}
			}
		}
	}

	/// <summary>
	/// Spawns a new police ship near the specified location.
	/// </summary>
	/// <returns>The ID of the spawned police ship.</returns>
	private ObjectID SpawnPoliceShipNear(ID<FactionRules> faction, Vector2 nearLoc)
	{
		BuiltinShipsDatabase builtinShips = GameApp.Rules.BuiltinShips;
		FastRand rand = Rand;
		ID<FactionRules>[] factions = new ID<FactionRules>[1] { faction };
		Range<int>? tier = GameMode.GetCurrentFameTitle().WantedPoliceTier;
		IEnumerable<ID<BuiltinShipTag>> policeShipTags = Rules.Wanted.PoliceShipTags;
		BuiltinShipRules bsr = builtinShips.GetRandomMatchingShip(rand, factions, tier, null, policeShipTags);
		if (bsr == null)
		{
			throw new InvalidOperationException("No police ships matching spawn criteria found.");
		}
		FactionRules fr = GameApp.Rules.GetFactionRules(faction);
		Vector2 spawnLoc = GetPoliceSpawnLoc(nearLoc);
		Direction spawnDir = spawnLoc.DirectionTo(in nearLoc);
		StasisShipSpawner sss = new StasisShipSpawner(Sim, bsr.ID, spawnLoc, SpawnedShipFeatures.None, Rand.UInt64())
		{
			AI = Rules.Wanted.PoliceAIType,
			Direction = spawnDir,
			ObjectAllegiance = fr.MilitaryPlayerIndex
		};
		if (Sim.Stasis.ShouldSpawnIntoStasis(spawnLoc))
		{
			Sim.Stasis.AddStasisSpawner(sss);
			return sss.ReservedObjectID;
		}
		SpawnPhysicalAfterPreload(sss, faction);
		return default;
	}

	/// <summary>
	/// Returns the location at which a police ship should spawn.
	/// </summary>
	private Vector2 GetPoliceSpawnLoc(Vector2 nearLoc)
	{
		int tries = 0;
		Vector2 loc;
		do
		{
			loc = nearLoc + Rand.Normal() * Rand.Single(Rules.Wanted.PoliceSpawnDistance);
			tries++;
		}
		while (tries < 100 && Sim.ShouldAIAvoidLocation(loc, Rules.Wanted.PoliceSpawnAvoidableDoodadTags, Rules.Wanted.PoliceSpawnAvoidableDoodadBuffer));
		return loc;
	}

	/// <summary>
	/// Spawns the specified ship after preloading it for a set amount of time.
	/// </summary>
	private async void SpawnPhysicalAfterPreload(StasisShipSpawner sss, ID<FactionRules> faction)
	{
		_asyncPoliceSpawns++;
		sss.Preload(Sim);
		using (Game?.BlockGameSaving())
		{
			await Sim.UntilLogicalTimeElapsed((float)Rules.Wanted.MultiThreadedPoliceSpawnDelay * (float)_asyncPoliceSpawns);
		}
		_asyncPoliceSpawns--;
		sss.Spawn(Sim);
		if (!_policeShips.TryGetValue(faction, out List<ObjectID> policeList))
		{
			_policeShips.Add(faction, policeList = new List<ObjectID>());
		}
		policeList.Add(sss.ReservedObjectID);
		Ship ship = Sim.Ships[sss.ReservedObjectID];
		ship.Renderer.AnimateFtlJumpIn(ship.WorldFlightDirection);
	}

	/// <summary>
	/// Creates or updates the WantedInfo associated with the specified ship and factions.
	/// </summary>
	private void CreateOrUpdateWantedInfo(ID<FactionRules> wantedBy, Ship ship)
	{
		WantedInfo info = null;
		if (_wantedShips.TryGetValue(wantedBy, out List<WantedInfo> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				WantedInfo wi = list[i];
				if (wi.Ship == ship)
				{
					info = wi;
					break;
				}
			}
		}
		FactionRules fr = GameApp.Rules.GetFactionRules(wantedBy);
		if (ship.IsWithinRadarOfTeam(fr.MilitaryPlayerIndex) || ship.IsWithinRadarOfTeam(fr.CivilianPlayerIndex) || ship.IsWithinRadarOfTeam(-1))
		{
			if (info == null)
			{
				info = new WantedInfo(ship);
				if (list == null)
				{
					_wantedShips.Add(fr.ID, list = new List<WantedInfo>());
				}
				list.Add(info);
			}
			info.LastKnownLocation = ship.DetWorldCenter;
			info.LastSeenTime = null;
			info.IsSearching = false;
		}
		else if (info != null)
		{
			WantedInfo wantedInfo = info;
			Time valueOrDefault = wantedInfo.LastSeenTime.GetValueOrDefault();
			if (!wantedInfo.LastSeenTime.HasValue)
			{
				valueOrDefault = Sim.LogicalTime;
				wantedInfo.LastSeenTime = valueOrDefault;
			}
		}
	}
}
