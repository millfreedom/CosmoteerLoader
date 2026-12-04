using System;
using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Pooling;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Manages all of the player's currently-active missions.
/// </summary>
internal class MissionManager : MissionList
{
	/// <summary>
	/// Contains members of Mission that should only be called by MissionManager.
	/// </summary>
	public new interface IMissionMembers
	{
		/// <summary>
		/// Will be called by the MissionManager when this mission becomes active.
		/// (Added to the player's list of active missions.)
		/// </summary>
		void OnActivated();

		/// <summary>
		/// Will be called by the MissionManager when this mission becomes inactive.
		/// (Removed from the player's list of active missions.)
		/// </summary>
		void OnDeactivated();

		/// <summary>
		/// Will be called by the MissionManager when this mission becomes tracked on the player's HUD.
		/// </summary>
		void OnTracked();

		/// <summary>
		/// Will be called by the MissionManager when this mission is no longer tracked on the player's HUD.
		/// </summary>
		void OnUntracked();
	}

	private readonly List<Mission> _trackedMissions = new List<Mission>();

	private readonly HashSet<ObjectID> _completedMissions = new HashSet<ObjectID>();

	private readonly Dictionary<MetaShip, (Mission? Mission, MissionAssociation Association, Time LastGetTime)> _shipAssociationCache = new Dictionary<MetaShip, (Mission, MissionAssociation, Time)>();

	private readonly Dictionary<POIDoodad, (Mission? Mission, MissionAssociation Association, Time LastGetTime)> _poiAssociationCache = new Dictionary<POIDoodad, (Mission, MissionAssociation, Time)>();

	private readonly Dictionary<MapNode, (Mission? Mission, MissionAssociation Association, Time LastGetTime)> _nodeAssociationCache = new Dictionary<MapNode, (Mission, MissionAssociation, Time)>();

	/// <summary>
	/// Gets the game that owns this MissionManager.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets all of the missions that are currently being tracked on the player's HUD.
	/// </summary>
	public IReadOnlyList<Mission> TrackedMissions => _trackedMissions;

	/// <summary>
	/// Invoked when the player has started tracking a mission on their HUD.
	/// </summary>
	public event EventHandler<Mission>? MissionTracked;

	/// <summary>
	/// Invoked when the player has stopped tracking a mission on their HUD.
	/// </summary>
	public event EventHandler<Mission>? MissionUntracked;

	/// <summary>
	/// Creates the MissionManager for the specified game.
	/// </summary>
	public MissionManager(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
	}

	/// <summary>
	/// Generates the integrity hash for this list of missions.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		using IEnumerator<Mission> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			Mission m = enumerator.Current;
			m.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Adds the specified mission to the player's list of active missions.
	/// </summary>
	public override void AddMission(Mission m)
	{
		AddMission(m);
	}

	/// <summary>
	/// Adds the specified mission to the player's list of active missions.
	/// </summary>
	public void AddMission(Mission m, bool track = false, bool newMissionAnim = false)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		base.AddMission(m);
		((IMissionMembers)m).OnActivated();
		m.Completed += OnMissionCompleted;
		m.Failed += OnMissionFailed;
		m.ObjectiveDisplayLinesChanged += OnMissionDisplayLinesChanged;
		if (track && m.Metatype.AutoTrack && _trackedMissions.Count < GameApp.Rules.CareerMode.Gui.Missions.MaxTrackedMissions)
		{
			TrackMission(m);
		}
		switch (m.Completion)
		{
		case CompletionState.InProgress:
			if (newMissionAnim)
			{
				GameMode.DoNewMissionAnimation(m);
			}
			break;
		case CompletionState.Completed:
			OnMissionCompleted(m, EventArgs.Empty);
			break;
		case CompletionState.Failed:
			OnMissionFailed(m, EventArgs.Empty);
			break;
		}
		ClearAssociateCaches();
	}

	/// <summary>
	/// Removes the specified mission from the player's list of active missions.
	/// </summary>
	public override void RemoveMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		if (_trackedMissions.Contains(m))
		{
			UntrackMission(m);
		}
		m.Completed -= OnMissionCompleted;
		m.Failed -= OnMissionFailed;
		m.ObjectiveDisplayLinesChanged -= OnMissionDisplayLinesChanged;
		((IMissionMembers)m).OnDeactivated();
		base.RemoveMission(m);
		ClearAssociateCaches();
	}

	/// <summary>
	/// Starts tracking the specified mission on the player's HUD. It must already be added to this manager.
	/// </summary>
	public void TrackMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		if (!ContainsMission(m))
		{
			throw new InvalidOperationException("Cannot track a mission before adding it.");
		}
		if (_trackedMissions.Contains(m))
		{
			throw new InvalidOperationException("The specified mission is already being tracked.");
		}
		_trackedMissions.Add(m);
		((IMissionMembers)m).OnTracked();
		MissionTracked?.Invoke(this, m);
		ClearAssociateCaches();
	}

	/// <summary>
	/// Stops tracking the specified mission on the player's HUD.
	/// </summary>
	public void UntrackMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		if (!_trackedMissions.Remove(m))
		{
			throw new InvalidOperationException("The specified mission was not being tracked.");
		}
		((IMissionMembers)m).OnUntracked();
		MissionUntracked?.Invoke(this, m);
		ClearAssociateCaches();
	}

	/// <summary>
	/// Returns whether the specified mission is currently tracked on the player's HUD.
	/// </summary>
	public bool IsTracked(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		return _trackedMissions.Contains(m);
	}

	/// <summary>
	/// Returns whether and how the specified ship is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(MetaShip ship, out Mission? mission)
	{
		if (_shipAssociationCache.TryGetValue(ship, out (Mission, MissionAssociation, Time) cached))
		{
			cached.Item3 = App.Clock.Time;
			_shipAssociationCache[ship] = cached;
			(mission, _, _) = cached;
			return cached.Item2;
		}
		MissionAssociation ret = MissionAssociation.None;
		mission = null;
		using (IEnumerator<Mission> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				Mission m = enumerator.Current;
				if (m.IsShipAssociated(ship))
				{
					if (_trackedMissions.Contains(m))
					{
						ret = MissionAssociation.Tracked;
						mission = m;
						break;
					}
					ret = MissionAssociation.Untracked;
					if (mission == null)
					{
						mission = m;
					}
				}
			}
		}
		_shipAssociationCache[ship] = (mission, ret, App.Clock.Time);
		return ret;
	}

	/// <summary>
	/// Returns whether and how the specified point of interest is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(POIDoodad poi, out Mission? mission)
	{
		if (_poiAssociationCache.TryGetValue(poi, out (Mission, MissionAssociation, Time) cached))
		{
			cached.Item3 = App.Clock.Time;
			_poiAssociationCache[poi] = cached;
			(mission, _, _) = cached;
			return cached.Item2;
		}
		MissionAssociation ret = MissionAssociation.None;
		mission = null;
		using (IEnumerator<Mission> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				Mission m = enumerator.Current;
				if (m.IsPOIAssociated(poi))
				{
					if (_trackedMissions.Contains(m))
					{
						ret = MissionAssociation.Tracked;
						mission = m;
						break;
					}
					ret = MissionAssociation.Untracked;
					if (mission == null)
					{
						mission = m;
					}
				}
			}
		}
		_poiAssociationCache[poi] = (mission, ret, App.Clock.Time);
		return ret;
	}

	/// <summary>
	/// Returns whether and how the specified galaxy MapNode is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(MapNode node, out Mission? mission)
	{
		if (_nodeAssociationCache.TryGetValue(node, out (Mission, MissionAssociation, Time) cached))
		{
			cached.Item3 = App.Clock.Time;
			_nodeAssociationCache[node] = cached;
			(mission, _, _) = cached;
			return cached.Item2;
		}
		MissionAssociation ret = MissionAssociation.None;
		mission = null;
		using (IEnumerator<Mission> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				Mission m = enumerator.Current;
				if (m.IsMapNodeAssociated(node))
				{
					if (_trackedMissions.Contains(m))
					{
						ret = MissionAssociation.Tracked;
						mission = m;
						break;
					}
					ret = MissionAssociation.Untracked;
					if (mission == null)
					{
						mission = m;
					}
				}
			}
		}
		_nodeAssociationCache[node] = (mission, ret, App.Clock.Time);
		return ret;
	}

	/// <summary>
	/// Expires the mission association caches so that the keys aren't leaked.
	/// </summary>
	public void ExpireMissionAssociationCaches()
	{
		ExpireMissionAssociationCache(_shipAssociationCache);
		ExpireMissionAssociationCache(_poiAssociationCache);
		ExpireMissionAssociationCache(_nodeAssociationCache);
	}

	/// <summary>
	/// Returns whether a mission with the specified ID has been completed.
	/// </summary>
	public bool IsMissionCompleted(ObjectID missionID)
	{
		return _completedMissions.Contains(missionID);
	}

	/// <summary>
	/// Reads the active missions from the specified reader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		base.ReadFrom(reader);
		if (reader.TryReadFromPath<Mission[]>("TrackedMissions", out var trackedMissions))
		{
			Mission[] array = trackedMissions;
			foreach (Mission m in array)
			{
				TrackMission(m);
			}
		}
		reader.TryReadContentFromPath("CompletedMissions", _completedMissions);
	}

	/// <summary>
	/// Writes the active missions to the specified writer.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		base.WriteTo(writer);
		writer.WriteToPath("TrackedMissions", _trackedMissions);
		writer.WriteToPath("CompletedMissions", _completedMissions);
	}

	/// <summary>
	/// Called when a mission has been completed.
	/// </summary>
	private void OnMissionCompleted(object? sender, EventArgs e)
	{
		Mission m = (Mission)sender;
		_completedMissions.Add(m.MissionID);
		GameMode.DoMissionCompletedAnimation(m);
		foreach (Reward reward in m.Rewards)
		{
			reward.GiveReward(Game);
		}
		if (!m.Metatype.KeepInLog)
		{
			RemoveMission(m);
		}
	}

	/// <summary>
	/// Called when a mission has been failed.
	/// </summary>
	private void OnMissionFailed(object? sender, EventArgs e)
	{
		Mission m = (Mission)sender;
		GameMode.DoMissionFailedAnimation(m);
		RemoveMission(m);
	}

	/// <summary>
	/// Called when a mission's display lines have changes.
	/// </summary>
	private void OnMissionDisplayLinesChanged(object? sender, EventArgs e)
	{
		ClearAssociateCaches();
	}

	/// <summary>
	/// Clears all the mission association caches.
	/// </summary>
	private void ClearAssociateCaches()
	{
		_shipAssociationCache.Clear();
		_poiAssociationCache.Clear();
		_nodeAssociationCache.Clear();
	}

	/// <summary>
	/// Expires the key/value pairs in the specified mission association cache.
	/// </summary>
	private void ExpireMissionAssociationCache<TKey>(Dictionary<TKey, (Mission?, MissionAssociation, Time LastGetTime)> cache) where TKey : notnull
	{
		TempList<TKey> toRemove = null;
		Time expireBefore = App.Clock.Time - 10f;
		foreach (KeyValuePair<TKey, (Mission, MissionAssociation, Time)> item in cache)
		{
			item.Deconstruct(out var key, out var value);
			(Mission, MissionAssociation, Time) tuple = value;
			TKey key2 = key;
			Time lastGetTime = tuple.Item3;
			if (lastGetTime < expireBefore)
			{
				if (toRemove == null)
				{
					toRemove = TempList<TKey>.Alloc();
				}
				toRemove.Add(key2);
			}
		}
		if (toRemove == null)
		{
			return;
		}
		foreach (TKey key3 in toRemove)
		{
			cache.Remove(key3);
		}
		toRemove.Dispose();
	}
}
