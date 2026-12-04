using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Represents the state of a single mission with some number of individual objectives.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class Mission : MissionList.IMissionMembers, MissionManager.IMissionMembers, IGenericSerializable
{
	/// <summary>
	/// Contains member of Objective that should only be called by Mission.
	/// </summary>
	public interface IObjectiveMembers
	{
		/// <summary>
		/// Will be called when this objective should register any event handlers it needs with the specified game.
		/// </summary>
		void RegisterEvents(GameRoot game, Mission m);

		/// <summary>
		/// Will be called when this objective should unregister any event handlers it has with the specified game.
		/// </summary>
		void UnregisterEvents(GameRoot game);
	}

	/// <summary>
	/// Provides a text string associated with a localization key and formatted with a map of named arguments.
	/// </summary>
	private class MissionString : ITextProvider
	{
		private readonly Mission _mission;

		private readonly string _key;

		private readonly bool _prependFaction;

		private readonly bool _prependTier;

		/// <summary>
		/// Gets the text associated with this FormattedKeyString.
		/// </summary>
		public string Text { get; private set; }

		/// <summary>
		/// Invoked when the text associated with this FormattedKeyString has been changed.
		/// </summary>
		public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

		/// <summary>
		/// Creates a new MissionString that accesses the text and formats it with the mission's named string arguments.
		/// </summary>
		public MissionString(Mission mission, string key, bool prependFaction = false, bool prependTier = false)
		{
			if (mission == null)
			{
				throw new ArgumentNullException("mission");
			}
			if (key == null)
			{
				throw new ArgumentNullException("key");
			}
			_mission = mission;
			_key = key;
			_prependFaction = prependFaction;
			_prependTier = prependTier;
			WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Strings), "LanguageLoaded", OnRefresh);
			mission.ObjectiveDisplayLinesChanged += OnRefresh;
			OnRefresh(null, EventArgs.Empty);
		}

		/// <summary>
		/// Returns the texted associated with this NameFormattedKeyString.
		/// </summary>
		public override string ToString()
		{
			return Text;
		}

		/// <summary>
		/// Called when the string should be refreshed.
		/// </summary>
		[MemberNotNull("Text")]
		private void OnRefresh(object? sender, EventArgs e)
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				if (_prependFaction)
				{
					ID<FactionRules>? faction = _mission.Faction;
					if (faction.HasValue)
					{
						ID<FactionRules> faction2 = faction.GetValueOrDefault();
						sb.Append(GameApp.Rules.GetFactionRules(faction2).TextIconXml);
					}
				}
				if (_prependTier)
				{
					Range<int>? tierRange = _mission.GetTierRange(_mission.Game.Sim);
					if (tierRange.HasValue)
					{
						Range<int> tierRange2 = tierRange.GetValueOrDefault();
						sb.Append(tierRange2.ToXmlTierString());
					}
				}
				if (sb.Length > 0)
				{
					sb.Append(' ');
				}
				using TempDictionary<string, object> args = TempDictionary<string, object>.Alloc();
				_mission.GetStringArgs(args);
				sb.Append(Strings.NamedFormatText(_key, args));
				string oldText = Text ?? "";
				Text = sb.ToString();
				if (oldText != Text)
				{
					TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldText, Text));
				}
			}
		}
	}

	private static readonly FameReward s_implicitFameReward = new FameReward(0);

	private readonly List<Objective> _objectives = new List<Objective>();

	private readonly List<Reward> _rewards = new List<Reward>();

	/// <summary>
	/// Gets the game that owns this mission.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager for this mission.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets this mission's metatype ID.
	/// </summary>
	[Serialize]
	public ID<MissionMetatype> MetatypeID { get; private set; }

	/// <summary>
	/// Gets the metatype information for this mission.
	/// </summary>
	public MissionMetatype Metatype => GameApp.Rules.CareerMode.MissionMetatypes[MetatypeID];

	/// <summary>
	/// Gets the ID for this mission unique within its context.
	/// </summary>
	[Serialize]
	public ObjectID MissionID { get; private set; }

	/// <summary>
	/// Gets or sets the faction associated with this mission, or null if it is not associated with a faction.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<FactionRules>? Faction { get; set; }

	/// <summary>
	/// Gets or sets the ID of the object that this mission spawned at, if any.
	/// </summary>
	[Serialize(Optional = true)]
	public (ObjectID MapNodeID, ObjectID ShipID)? SpawnedAt { get; set; }

	/// <summary>
	/// Gets whether this mission is associated with the current star system.
	/// </summary>
	public bool IsLocal => IsMapNodeAssociated(Game.CurrentMapNode);

	/// <summary>
	/// Gets this mission's name.
	/// </summary>
	public ITextProvider Name => field ?? (field = new MissionString(this, Metatype.NameKey));

	/// <summary>
	/// Gets this mission's description.
	/// </summary>
	public ITextProvider? Description
	{
		get
		{
			if (Metatype.DescriptionKey == null)
			{
				return null;
			}
			return field ?? (field = new MissionString(this, Metatype.DescriptionKey));
		}
	}

	/// <summary>
	/// Gets an XML-formatted text provider that shows the mission's name alongside its tier, if any.
	/// </summary>
	public ITextProvider NameAndInfo => field ?? (field = new MissionString(this, Metatype.NameKey, prependFaction: true, prependTier: true));

	/// <summary>
	/// Gets the individual objectives that must be completed to complete this mission.
	/// </summary>
	public IReadOnlyList<Objective> Objectives => _objectives;

	/// <summary>
	/// Gets the list of rewards to be given to the player upon completion of this mission.
	/// </summary>
	public IReadOnlyList<Reward> Rewards => _rewards;

	/// <summary>
	/// Gets whether this mission is currently active. (Progress can be made on it.)
	/// </summary>
	public bool IsActive
	{
		get;
		private set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (field)
			{
				foreach (Objective o in _objectives)
				{
					if (o.IsActive)
					{
						((IObjectiveMembers)o).RegisterEvents(Game, this);
					}
				}
				return;
			}
			foreach (Objective o2 in _objectives)
			{
				if (o2.IsActive)
				{
					((IObjectiveMembers)o2).UnregisterEvents(Game);
				}
			}
		}
	}

	/// <summary>
	/// Gets the current completion state of this mission.
	/// </summary>
	[Serialize(Optional = true)]
	public CompletionState Completion
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				switch (field)
				{
				case CompletionState.Completed:
					Completed?.Invoke(this, EventArgs.Empty);
					break;
				case CompletionState.Failed:
					Failed?.Invoke(this, EventArgs.Empty);
					break;
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this mission is currently being tracked on the player's HUD.
	/// </summary>
	public bool IsTracked { get; private set; }

	/// <summary>
	/// Gets the clock tick on which this mission was created.
	/// </summary>
	[Serialize(Optional = true)]
	public int CreationTick { get; private set; }

	/// <summary>
	/// Gets or sets the amount of fame that the player must have to be given and able to accept this mission.
	/// </summary>
	[Serialize(Optional = true)]
	public int FamePrereq { get; set; }

	/// <summary>
	/// Gets or sets the mission that must be completed before the player is able to accept this mission.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? MissionPrereq { get; set; }

	/// <summary>
	/// If not null, indicates that this mission is only available within the specified map nodes.
	/// </summary>
	[Serialize(Optional = true)]
	public List<ObjectID>? AvailableInMapNodes { get; set; }

	/// <summary>
	/// Gets or sets if this mission is a delivery mission.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ShouldCheckDeliveryCapacity { get; set; }

	/// <summary>
	/// Invoked when this mission becomes completed.
	/// </summary>
	public event EventHandler<EventArgs>? Completed;

	/// <summary>
	/// Invoked when this mission becomes failed.
	/// </summary>
	public event EventHandler<EventArgs>? Failed;

	/// <summary>
	/// Invoked when an objective has been added to this mission.
	/// </summary>
	public event EventHandler<Objective>? ObjectiveAdded;

	/// <summary>
	/// Invoked when an objective has been removed from this mission.
	/// </summary>
	public event EventHandler<Objective>? ObjectiveRemoved;

	/// <summary>
	/// Invoked when this objective's display lines have changed and need to be updated.
	/// </summary>
	public event EventHandler<EventArgs>? ObjectiveDisplayLinesChanged;

	/// <summary>
	/// Invoked when this mission becomes tracked on the player's HUD.
	/// </summary>
	public event EventHandler<EventArgs>? Tracked;

	/// <summary>
	/// Invoked when this mission is no longer tracked on the player's HUD.
	/// </summary>
	public event EventHandler<EventArgs>? Untracked;

	/// <summary>
	/// Creates a new Mission.
	/// </summary>
	public Mission(GameRoot game, ID<MissionMetatype> metatypeID, ID<FactionRules>? faction = null, ObjectID id = default(ObjectID))
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		MetatypeID = metatypeID;
		Faction = faction;
		MissionID = id;
		if (game.Sim != null)
		{
			CreationTick = game.Sim.Tick;
		}
	}

	/// <summary>
	/// Reads a Mission from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected Mission(GenericSerialReader reader)
	{
		using (SerialState.BeginOperation())
		{
			SerialState.CurrentOperation.SetCustomObject(this);
			Game = SerialState.CurrentOperation.GetCustomObject<GameRoot>();
			reader.ReflectiveRead(this);
			Objective[] objectives = reader.ReadFromPath<Objective[]>("Objectives");
			Objective[] array = objectives;
			foreach (Objective o in array)
			{
				AddObjective(o);
			}
			Reward[] rewards = reader.ReadFromPath<Reward[]>("Rewards");
			Reward[] array2 = rewards;
			foreach (Reward r in array2)
			{
				AddReward(r);
			}
		}
	}

	/// <summary>
	/// Generates the integrity hash for this mission.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		MissionID.GetIntegrityHash(iHash);
		MetatypeID.GetIntegrityHash(iHash);
		Faction.GetValueOrDefault().GetIntegrityHash(iHash);
		IsActive.GetIntegrityHash(iHash);
		Completion.GetIntegrityHash(iHash);
		_objectives.Count.GetIntegrityHash(iHash);
		foreach (Objective o in _objectives)
		{
			o.GetIntegrityHash(iHash);
		}
		_rewards.Count.GetIntegrityHash(iHash);
		foreach (Reward r in _rewards)
		{
			r.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Gets the level of danger expected during this mission, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public Range<int>? GetTierRange(SimRoot curSim)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		Range<int>? ret = null;
		for (int i = 0; i < _objectives.Count; i++)
		{
			Range<int>? tierRange = _objectives[i].GetTierRange(curSim);
			if (tierRange.HasValue)
			{
				Range<int> tierRange2 = tierRange.GetValueOrDefault();
				ret = new Range<int>(Mathx.Min(tierRange2.Min, ret?.Min ?? int.MaxValue), Mathx.Max(tierRange2.Max, ret?.Max ?? int.MinValue));
			}
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified Objective to this mission.
	/// </summary>
	public void AddObjective(Objective o)
	{
		if (o == null)
		{
			throw new ArgumentNullException("o");
		}
		_objectives.Add(o);
		o.Activated += OnObjectiveActivated;
		o.Deactivated += OnObjectiveDeactivated;
		if (o.IsActive)
		{
			OnObjectiveActivated(o, EventArgs.Empty);
		}
		o.Completed += OnObjectiveCompleted;
		o.Failed += OnObjectiveFailed;
		o.DisplayLinesChanged += OnMissionDisplayLinesChanged;
		ObjectiveAdded?.Invoke(this, o);
		ObjectiveDisplayLinesChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the specified Objective from this mission.
	/// (This is atypical.)
	/// </summary>
	public void RemoveObjective(Objective o)
	{
		if (o == null)
		{
			throw new ArgumentNullException("o");
		}
		o.DisplayLinesChanged -= OnMissionDisplayLinesChanged;
		o.Failed -= OnObjectiveFailed;
		o.Completed -= OnObjectiveCompleted;
		if (o.IsActive)
		{
			OnObjectiveDeactivated(o, EventArgs.Empty);
		}
		o.Deactivated -= OnObjectiveDeactivated;
		o.Activated -= OnObjectiveActivated;
		_objectives.Remove(o);
		ObjectiveRemoved?.Invoke(this, o);
		ObjectiveDisplayLinesChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Adds the specified reward for completion this mission.
	/// </summary>
	public void AddReward(Reward r)
	{
		if (r == null)
		{
			throw new ArgumentNullException("r");
		}
		_rewards.Add(r);
	}

	/// <summary>
	/// Removes the specified reward for completing this mission.
	/// </summary>
	public void RemoveReward(Reward r)
	{
		if (r == null)
		{
			throw new ArgumentNullException("r");
		}
		_rewards.Remove(r);
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	public void GetObjectiveDisplayLines(List<Objective.DisplayLine> lines)
	{
		if (lines == null)
		{
			throw new ArgumentNullException("lines");
		}
		foreach (Objective o in _objectives)
		{
			o.GetDisplayLines(lines, Game, Completion);
		}
	}

	/// <summary>
	/// Refreshes the state of all the objective display lines for this mission.
	/// </summary>
	public void RefreshObjectiveDisplayLines()
	{
		foreach (Objective o in _objectives)
		{
			o.RefreshDisplayLines(Game);
		}
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public void GetRewardDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines)
	{
		if (lines == null)
		{
			throw new ArgumentNullException("lines");
		}
		using TempDictionary<int, int> implicitFame = TempDictionary<int, int>.Alloc();
		GetImplicitFameReward(implicitFame);
		foreach (Objective obj in _objectives)
		{
			obj.GetRewardDisplayLines(lines, Game, implicitFame);
		}
		foreach (Reward r in _rewards)
		{
			r.GetDisplayLines(lines, Game, implicitFame);
			if (r is FameReward fr)
			{
				implicitFame.Remove(fr.MaxFame);
			}
		}
		foreach (var (maxFame, fame) in implicitFame)
		{
			s_implicitFameReward.Fame = fame;
			s_implicitFameReward.MaxFame = maxFame;
			s_implicitFameReward.GetDisplayLines(lines, Game);
		}
	}

	/// <summary>
	/// Called while inactive to check to see if this mission has expired should be removed from any list of available missions it is in.
	/// </summary>
	public bool CheckExpired()
	{
		foreach (Objective o in _objectives)
		{
			if (o.CheckExpired(Game))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode of the closest active objective that has a location, or null if no active objectives have a location.
	/// </summary>
	public MapNode? GetClosestObjectiveMapNode(out float closestDist)
	{
		MapNode closest = null;
		closestDist = float.PositiveInfinity;
		foreach (Objective o in _objectives)
		{
			if (o.Completion == CompletionState.InProgress)
			{
				MapNode node = o.GetClosestMapNode(Game, out var d);
				if (node != null && d < closestDist)
				{
					closest = node;
					closestDist = d;
				}
			}
		}
		return closest;
	}

	/// <summary>
	/// Returns the distance from the current galaxy MapNode to the closest of the active objectives,
	/// or positive infinity if either there is no path
	/// </summary>
	public float GetDistanceToClosestObjectiveMapNode()
	{
		GetClosestObjectiveMapNode(out var closestDist);
		return closestDist;
	}

	/// <summary>
	/// Returns the objective that is closest to the player's ships of all the active objectives within the current system.
	/// </summary>
	public Objective? GetClosestObjective(out float closestDist)
	{
		closestDist = float.PositiveInfinity;
		Objective closestObjective = null;
		foreach (Objective o in _objectives)
		{
			Circle? areaLocation = o.GetAreaLocation(Game);
			if (!areaLocation.HasValue)
			{
				continue;
			}
			Circle c = areaLocation.GetValueOrDefault();
			foreach (Ship ship in Game.Sim.Ships.LocalPlayerSignificantShips)
			{
				float d = ship.WorldBoundingCircle.DistanceTo(in c);
				if (d <= 0f)
				{
					closestDist = 0f;
					return o;
				}
				if (d < closestDist)
				{
					closestDist = d;
					closestObjective = o;
				}
			}
		}
		return closestObjective;
	}

	/// <summary>
	/// Returns the current time remaining for this mission, or null if there is no time limit.
	/// </summary>
	public Time? GetTimeRemaining()
	{
		Time? minRemaining = null;
		foreach (Objective o in _objectives)
		{
			Time? timeRemaining = o.GetTimeRemaining(Game);
			if (timeRemaining.HasValue)
			{
				Time t = timeRemaining.GetValueOrDefault();
				if (minRemaining.HasValue)
				{
					Time t2 = minRemaining.GetValueOrDefault();
					minRemaining = Mathx.Min(t, t2);
				}
				else
				{
					minRemaining = t;
				}
			}
		}
		return minRemaining;
	}

	/// <summary>
	/// Returns the closest distance from any of the player's ships to any of the active objectives within the current system.
	/// </summary>
	public float GetDistanceToClosestObjective()
	{
		GetClosestObjective(out var closestDist);
		return closestDist;
	}

	/// <summary>
	/// Returns whether this mission should be prioritized on the HUD's list of automatic missions.
	/// </summary>
	public bool PrioritizeOnHud()
	{
		foreach (Objective o in _objectives)
		{
			if (o.PrioritizeOnHud(Game))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any of this mission's objectives match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public bool HasObjective(Predicate<Objective> condition, bool activeOnly = false)
	{
		foreach (Objective o in _objectives)
		{
			if (o.HasObjective(condition, activeOnly))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Gets this mission's objectives that matches the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public void GetObjectives<TObjective>(List<TObjective> objectives, Predicate<Objective>? condition = null, bool activeOnly = false) where TObjective : Objective
	{
		foreach (Objective o in _objectives)
		{
			o.GetObjectives(objectives, condition, activeOnly);
		}
	}

	/// <summary>
	/// Returns the value on which this mission should be sorted when sorting by the specified type.
	/// </summary>
	public int GetRewardSortValue(Reward.SortValueType valueType)
	{
		using TempDictionary<int, int> implicitFame = TempDictionary<int, int>.Alloc();
		GetImplicitFameReward(implicitFame);
		int totalImplicitFame = implicitFame.Values.Sum();
		int total = 0;
		foreach (Reward r in _rewards)
		{
			total += r.GetRewardSortValue(valueType, Game, totalImplicitFame);
		}
		return total;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this mission.
	/// </summary>
	public bool IsShipAssociated(MetaShip ship)
	{
		foreach (Objective o in _objectives)
		{
			if (o.IsShipAssociated(ship))
			{
				return true;
			}
		}
		MetaFtlGate? gate = MetaFtlGate.GetGate(ship);
		if (gate.HasValue)
		{
			MetaFtlGate gate2 = gate.GetValueOrDefault();
			if (gate2.DestinationNode != null && IsMapNodeAssociated(gate2.DestinationNode))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this mission.
	/// </summary>
	public bool IsPOIAssociated(POIDoodad poi)
	{
		foreach (Objective o in _objectives)
		{
			if (o.IsPOIAssociated(poi))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified galaxy MapNode is associated with this mission.
	/// </summary>
	public bool IsMapNodeAssociated(MapNode node)
	{
		foreach (Objective o in _objectives)
		{
			if (o.IsMapNodeAssociated(node))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Fills the specified dictionary with the amount of fame implicitly rewarded by this mission for each possible maximum fame value.
	/// </summary>
	/// <param name="implicitFame">A dictionary mapping maximum fame to earned fame for that maximum fame. May already have some fame in it which should be considered when updating it.</param>
	public void GetImplicitFameReward(Dictionary<int, int> implicitFame)
	{
		for (int i = 0; i < _objectives.Count; i++)
		{
			_objectives[i].GetImplicitFameReward(Game, implicitFame);
		}
	}

	/// <summary>
	/// Fills the specified set with the allegiance indexes of the enemies that the player must fight for this mission.
	/// </summary>
	public void GetEnemyAllegiances(SimRoot sim, HashSet<int> enemyAllegiances)
	{
		for (int i = 0; i < _objectives.Count; i++)
		{
			_objectives[i].GetEnemyAllegiances(sim, enemyAllegiances);
		}
	}

	/// <summary>
	/// Fills the specified list with the factions that the player must fight for this mission.
	/// </summary>
	public void GetEnemyFactions(SimRoot sim, List<ID<FactionRules>> enemyFactions)
	{
		using TempHashSet<int> enemyAllegiances = TempHashSet<int>.Alloc();
		GetEnemyAllegiances(sim, enemyAllegiances);
		if (enemyAllegiances.Count <= 0)
		{
			return;
		}
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions)
		{
			if (enemyAllegiances.Contains(fr.MilitaryPlayerIndex) || enemyAllegiances.Contains(fr.CivilianPlayerIndex))
			{
				enemyFactions.Add(fr.ID);
			}
		}
	}

	/// <summary>
	/// Returns whether this mission can be accepted by the player from within the specified SimRoot.
	/// </summary>
	public bool CanAccept(SimRoot curSim)
	{
		if (!_SatisfiesPrereqs() && !_OverridePrereqs())
		{
			return false;
		}
		if (AvailableInMapNodes != null && !AvailableInMapNodes.Contains(curSim.MapNode.UniqueID))
		{
			return false;
		}
		return true;
		bool _OverridePrereqs()
		{
			for (int i = 0; i < _objectives.Count; i++)
			{
				if (!_objectives[i].OverridePrereqs(Game))
				{
					return false;
				}
			}
			return true;
		}
		bool _SatisfiesPrereqs()
		{
			CareerGameModeManager mode = (CareerGameModeManager)Game.Mode;
			if (mode.PlayerFame < FamePrereq)
			{
				return false;
			}
			ObjectID? missionPrereq = MissionPrereq;
			if (missionPrereq.HasValue)
			{
				ObjectID id = missionPrereq.GetValueOrDefault();
				if (!mode.Missions.IsMissionCompleted(id))
				{
					return false;
				}
			}
			if (ShouldCheckDeliveryCapacity && !IsEnoughSpaceForDeliveryMission(curSim))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.ReflectiveWrite(this);
		writer.WriteToPath("Objectives", _objectives);
		writer.WriteToPath("Rewards", _rewards);
	}

	/// <summary>
	/// Sets the unique ID of this mission within its list.
	/// </summary>
	void MissionList.IMissionMembers.SetID(ObjectID id)
	{
		MissionID = id;
	}

	/// <summary>
	/// Will be called by the MissionsManager when this mission becomes active.
	/// (Added to the player's list of active missions.)
	/// </summary>
	void MissionManager.IMissionMembers.OnActivated()
	{
		IsActive = true;
	}

	/// <summary>
	/// Will be called by the MissionsManager when this mission becomes inactive.
	/// (Removed from the player's list of active missions.)
	/// </summary>
	void MissionManager.IMissionMembers.OnDeactivated()
	{
		IsActive = false;
	}

	/// <summary>
	/// Will be called by the MissionsManager when this mission becomes tracked on the player's HUD.
	/// </summary>
	void MissionManager.IMissionMembers.OnTracked()
	{
		IsTracked = true;
		Tracked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Will be called by the MissionsManager when this mission is no longer tracked on the player's HUD.
	/// </summary>
	void MissionManager.IMissionMembers.OnUntracked()
	{
		IsTracked = false;
		Untracked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when an objective of this mission has been activated.
	/// </summary>
	private void OnObjectiveActivated(object? sender, EventArgs e)
	{
		if (IsActive)
		{
			Objective o = (Objective)sender;
			((IObjectiveMembers)o).RegisterEvents(Game, this);
		}
	}

	/// <summary>
	/// Called when an objective of this mission has been deactivated.
	/// </summary>
	private void OnObjectiveDeactivated(object? sender, EventArgs e)
	{
		if (IsActive)
		{
			Objective o = (Objective)sender;
			((IObjectiveMembers)o).UnregisterEvents(Game);
		}
		CheckForFailed();
	}

	/// <summary>
	/// Called when an objective of this mission has been completed.
	/// </summary>
	private void OnObjectiveCompleted(object? sender, EventArgs e)
	{
		CheckForCompleted();
	}

	/// <summary>
	/// Called when an objective of this mission has been failed.
	/// </summary>
	private void OnObjectiveFailed(object? sender, EventArgs e)
	{
		CheckForFailed();
	}

	/// <summary>
	/// Called when a mission's ObjectiveDisplayLinesChanged event is invoked.
	/// </summary>
	private void OnMissionDisplayLinesChanged(object? sender, EventArgs e)
	{
		ObjectiveDisplayLinesChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Checks to see if this mission has been completed and, if so, changes its Completion state and fires the Completed event.
	/// </summary>
	private void CheckForCompleted()
	{
		if (Completion != CompletionState.InProgress)
		{
			return;
		}
		foreach (Objective o in _objectives)
		{
			if (o.Completion != CompletionState.Completed)
			{
				return;
			}
		}
		Completion = CompletionState.Completed;
	}

	/// <summary>
	/// Checks to see if this mission has been failed and, if so, changes its Completion state and fires the Failed event.
	/// </summary>
	private void CheckForFailed()
	{
		if (Completion != CompletionState.InProgress)
		{
			return;
		}
		foreach (Objective o in _objectives)
		{
			if (!o.IsActive && o.Completion == CompletionState.Failed)
			{
				Completion = CompletionState.Failed;
				break;
			}
		}
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	private void GetStringArgs(Dictionary<string, object?> args)
	{
		MapNode node = null;
		foreach (Objective o in _objectives)
		{
			o.GetStringArgs(args, Game);
			if (node == null)
			{
				node = o.GetFirstMapNode(Game);
			}
		}
		if (node != null)
		{
			args["mission_location"] = node.Name;
		}
		else
		{
			args["mission_location"] = Strings.GetText("Misc/Unknown");
		}
		ID<FactionRules>? faction = Faction;
		if (faction.HasValue)
		{
			ID<FactionRules> faction2 = faction.GetValueOrDefault();
			args["faction_name"] = GameApp.Rules.GetFactionRules(faction2).NameKey.Text;
		}
		else
		{
			args["faction_name"] = Strings.GetText("Misc/Unknown");
		}
		foreach (Reward r in _rewards)
		{
			r.GetStringArgs(args, Game);
		}
	}

	/// <summary>
	/// Checks if there is enough space in terms of recourses for the delivery mission.  Returns true if not a delivery mission
	/// </summary>
	private bool IsEnoughSpaceForDeliveryMission(SimRoot curSim)
	{
		CareerSimModeManager mode = (CareerSimModeManager)curSim.Mode;
		using TempList<Objective> matchingObjectives = TempList<Objective>.Alloc();
		GetObjectives(matchingObjectives, (Objective objective) => objective is DeliverResourcesObjective);
		using TempDictionary<ID<ResourceRules>, int> plannedDeliveries = TempDictionary<ID<ResourceRules>, int>.Alloc();
		foreach (Objective o in matchingObjectives)
		{
			DeliverResourcesObjective deliverResourcesObjective = (DeliverResourcesObjective)o;
			int requiredAmount = deliverResourcesObjective.TargetCount;
			ID<ResourceRules> resourceType = deliverResourcesObjective.ResourceType;
			ObjectiveTargetShip targetShipObjective = deliverResourcesObjective.ToShip;
			if (targetShipObjective.TargetShip != null)
			{
				int remainingCapacity = targetShipObjective.TargetShip.Resources.GetRemainingCapacity(resourceType, includeUntypedStorages: true, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, applyResourceLimit: true, plannedDeliveries);
				if (remainingCapacity < requiredAmount)
				{
					return false;
				}
				plannedDeliveries.AddCount(resourceType, requiredAmount);
			}
		}
		return true;
	}
}
