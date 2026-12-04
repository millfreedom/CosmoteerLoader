using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective that contains multiple sub-objectives that can be completed in any order.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AnyOrder")]
internal class AnyOrderObjective : Objective
{
	/// <summary>
	/// Spawns any-order mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "AnyOrder")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize]
		[PortableHash]
		public ObjectiveSpawner[] SubObjectives;

		[Serialize(Optional = true)]
		[PortableHash]
		public TierCombine TierCombineMode;

		[Serialize(Optional = true)]
		[PortableHash]
		public int TierOffset;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? NumRequiredToComplete;

		[Serialize(Optional = true)]
		public string? OverrideDisplayFormatKey;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			AnyOrderObjective ret = new AnyOrderObjective(CreateSubObjectives(sim, mission, rand, objects, loc, out invalid));
			ret.TierCombineMode = TierCombineMode;
			ret.TierOffset = TierOffset;
			ret.NumRequiredToComplete = NumRequiredToComplete;
			ret.OverrideDisplayFormatKey = OverrideDisplayFormatKey;
			if (ret.SubObjectives.Count <= 0)
			{
				return null;
			}
			return ret;
		}

		/// <summary>
		/// Creates the list of sub-objectives.
		/// </summary>
		protected List<Objective> CreateSubObjectives(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			List<Objective> ret = new List<Objective>();
			invalid = false;
			ObjectiveSpawner[] subObjectives = SubObjectives;
			foreach (ObjectiveSpawner os in subObjectives)
			{
				Objective o = os.CreateObjective(sim, mission, rand, objects, loc, out var subInvalid);
				invalid |= subInvalid;
				if (o != null)
				{
					ret.Add(o);
				}
			}
			return ret;
		}
	}

	[Serialize(Alias = "SubObjectives", Read = false)]
	private readonly List<Objective> _subObjectives = new List<Objective>();

	/// <summary>
	/// Returns a read-only collection of all of the sub-objectives of this AnyOrderObjective.
	/// </summary>
	public IReadOnlyList<Objective> SubObjectives => _subObjectives;

	/// <summary>
	/// Gets how the tiers of sub-objectives should be combined.
	/// </summary>
	[Serialize(Optional = true)]
	public TierCombine TierCombineMode { get; set; }

	/// <summary>
	/// Gets how many tiers should be added or subtracted from the calculated tier.
	/// </summary>
	[Serialize(Optional = true)]
	public int TierOffset { get; set; }

	/// <summary>
	/// Gets how many sub-objectives must be completed to complete this objective, or null if all sub-objectives must be completed.
	/// </summary>
	[Serialize(Optional = true)]
	public int? NumRequiredToComplete { get; set; }

	/// <summary>
	/// Gets or sets the format key to use when displaying this objective's text, or null to use the children.
	/// </summary>
	[Serialize(Optional = true)]
	public string? OverrideDisplayFormatKey { get; set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "AnyOrder";

	/// <summary>
	/// Creates a new AnyOrderObjective.
	/// </summary>
	public AnyOrderObjective(IEnumerable<Objective?> subObjectives)
	{
		if (subObjectives == null)
		{
			throw new ArgumentNullException("subObjectives");
		}
		foreach (Objective obj in subObjectives)
		{
			if (obj != null)
			{
				AddSubObjective(obj);
			}
		}
		if (_subObjectives.Count == 0)
		{
			Completion = CompletionState.Completed;
		}
	}

	/// <summary>
	/// Reads an AnyOrderObjective from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected AnyOrderObjective(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		List<Objective> subObjectives = reader.ReadFromPath<List<Objective>>("SubObjectives");
		foreach (Objective o in subObjectives)
		{
			AddSubObjective(o);
		}
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		Range<int>? ret = null;
		Range<int> valueAccumulator = default;
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			CombineTiers(curSim.Game, ref ret, _subObjectives[i].GetTierRange(curSim), TierCombineMode, ref valueAccumulator);
		}
		if (ret.HasValue)
		{
			Range<int> tierRange = ret.GetValueOrDefault();
			return new Range<int>(tierRange.Min + TierOffset, tierRange.Max + TierOffset);
		}
		return null;
	}

	/// <summary>
	/// Adds the specified objective as a sub-objective of this AnyOrderObjective.
	/// </summary>
	public void AddSubObjective(Objective o)
	{
		if (o == null)
		{
			throw new ArgumentNullException("o");
		}
		_subObjectives.Add(o);
		if (Mission != null)
		{
			RegisterSubObjective(o);
			if (o.Completion == CompletionState.Failed)
			{
				OnSubObjectiveFailed(o, EventArgs.Empty);
			}
		}
		o.DisplayLinesChanged += OnSubObjectiveDisplayLinesChanged;
	}

	/// <summary>
	/// Removes the specified objective as a sub-objective of this AnyOrderObjective.
	/// </summary>
	public void RemoveSubObjective(Objective o)
	{
		if (o == null)
		{
			throw new ArgumentNullException("o");
		}
		int index = _subObjectives.IndexOf(o);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified Objective was not a sub-objective of this SequentialObjective.");
		}
		_subObjectives.RemoveAt(index);
		if (Mission != null)
		{
			UnregisterSubObjective(o);
		}
		o.DisplayLinesChanged -= OnSubObjectiveDisplayLinesChanged;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_subObjectives.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetIntegrityHash(iHash);
		}
		TierCombineMode.GetIntegrityHash(iHash);
		TierOffset.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			if (_subObjectives[i].Completion == CompletionState.InProgress && _subObjectives[i].CanFocusDisplayLine(game))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			if (_subObjectives[i].CanFocusDisplayLine(game) && _subObjectives[i].Completion == CompletionState.InProgress)
			{
				_subObjectives[i].OnDisplayLineFocused(game);
				break;
			}
		}
	}

	/// <summary>
	/// Should be called while display lines for this objective are being displayed to refresh their appearance.
	/// </summary>
	public override void RefreshDisplayLines(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].RefreshDisplayLines(game);
		}
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed for this objective's rewards.
	/// </summary>
	public override void GetRewardDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetRewardDisplayLines(lines, game, implicitFame);
		}
		base.GetRewardDisplayLines(lines, game, implicitFame);
	}

	/// <summary>
	/// Returns the amount of time remaining to complete this objective.
	/// </summary>
	public override Time? GetTimeRemaining(GameRoot game)
	{
		Time? minRemaining = null;
		foreach (Objective o in _subObjectives)
		{
			Time? timeRemaining = o.GetTimeRemaining(game);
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
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			if (_subObjectives[i].CheckExpired(game))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			MapNode node = _subObjectives[i].GetFirstMapNode(game);
			if (node != null)
			{
				return node;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the closest galaxy MapNode associated with this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetClosestMapNode(GameRoot game, out float closestDist)
	{
		MapNode closestNode = null;
		closestDist = float.PositiveInfinity;
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			MapNode node = _subObjectives[i].GetClosestMapNode(game, out var d);
			if (node != null && d < closestDist)
			{
				closestNode = node;
				closestDist = d;
			}
		}
		return closestNode;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public override Circle? GetAreaLocation(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			Circle? areaLocation = o.GetAreaLocation(game);
			if (areaLocation.HasValue)
			{
				return areaLocation.GetValueOrDefault();
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether missions with this objective should be prioritized on the HUD.
	/// </summary>
	public override bool PrioritizeOnHud(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			if (o.PrioritizeOnHud(game))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			if (o.Completion == CompletionState.InProgress && o.IsShipAssociated(ship))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public override bool IsPOIAssociated(POIDoodad poi)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			if (o.Completion == CompletionState.InProgress && o.IsPOIAssociated(poi))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified MapNode is associated with this objective.
	/// </summary>
	public override bool IsMapNodeAssociated(MapNode node)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			if (o.Completion == CompletionState.InProgress && o.IsMapNodeAssociated(node))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetStringArgs(args, game);
		}
	}

	/// <summary>
	/// Fills the specified dictionary with the amount of fame implicitly rewarded by this objective for each possible maximum fame value.
	/// </summary>
	/// <param name="implicitFame">A dictionary mapping maximum fame to earned fame for that maximum fame. May already have some fame in it which should be considered when updating it.</param>
	public override void GetImplicitFameReward(GameRoot game, Dictionary<int, int> implicitFame)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetImplicitFameReward(game, implicitFame);
		}
	}

	/// <summary>
	/// Fills the specified set with the allegiance indexes of the enemies that the player must fight for this objective.
	/// </summary>
	public override void GetEnemyAllegiances(SimRoot sim, HashSet<int> enemyAllegiances)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetEnemyAllegiances(sim, enemyAllegiances);
		}
	}

	/// <summary>
	/// Returns whether this objective or any of its sub-objectives match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public override bool HasObjective(Predicate<Objective> condition, bool activeOnly = false)
	{
		if (base.HasObjective(condition, activeOnly))
		{
			return true;
		}
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			if (_subObjectives[i].HasObjective(condition, activeOnly))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Gets the objectives or any of its sub-objectives that match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public override void GetObjectives<TObjective>(List<TObjective> objectives, Predicate<Objective>? condition = null, bool activeOnly = false)
	{
		base.GetObjectives(objectives, condition, activeOnly);
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			_subObjectives[i].GetObjectives(objectives, condition, activeOnly);
		}
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		if (base.OverridePrereqs(game))
		{
			return true;
		}
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			if (!_subObjectives[i].OverridePrereqs(game))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			Objective o = _subObjectives[i];
			RegisterSubObjective(o);
		}
		if (isLoading)
		{
			return;
		}
		for (int j = 0; j < _subObjectives.Count; j++)
		{
			Objective o2 = _subObjectives[j];
			if (o2.Completion == CompletionState.Completed)
			{
				OnSubObjectiveCompleted(o2, EventArgs.Empty);
			}
			else if (o2.Completion == CompletionState.Failed)
			{
				OnSubObjectiveFailed(o2, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		for (int i = 0; i < _subObjectives.Count; i++)
		{
			UnregisterSubObjective(_subObjectives[i]);
		}
	}

	/// <summary>
	/// Registers the specified sub-objective.
	/// </summary>
	private void RegisterSubObjective(Objective o)
	{
		((Mission.IObjectiveMembers)o).RegisterEvents(Mission.Game, Mission);
		o.Completed += OnSubObjectiveCompleted;
		o.Failed += OnSubObjectiveFailed;
	}

	/// <summary>
	/// Unregisters the specified sub-objective.
	/// </summary>
	private void UnregisterSubObjective(Objective o)
	{
		o.Completed -= OnSubObjectiveCompleted;
		o.Failed -= OnSubObjectiveFailed;
		((Mission.IObjectiveMembers)o).UnregisterEvents(Mission.Game);
	}

	/// <summary>
	/// Called when a sub-objective has been completed.
	/// </summary>
	private void OnSubObjectiveCompleted(object? sender, EventArgs e)
	{
		if (NumRequiredToComplete.HasValue)
		{
			if (Enumerable.Count(_subObjectives, (Objective o) => o.Completion == CompletionState.Completed) >= NumRequiredToComplete.Value)
			{
				Complete();
			}
		}
		else if (_subObjectives.All((Objective o) => o.Completion == CompletionState.Completed))
		{
			Complete();
		}
	}

	/// <summary>
	/// Called when a sub-objective has been failed.
	/// </summary>
	private void OnSubObjectiveFailed(object? sender, EventArgs e)
	{
		if (NumRequiredToComplete.HasValue)
		{
			if (Enumerable.Count(_subObjectives, (Objective o) => o.Completion != CompletionState.Failed) < NumRequiredToComplete.Value)
			{
				Fail();
			}
		}
		else
		{
			Fail();
		}
	}

	/// <summary>
	/// Called when a sub-objective's display lines have changed.
	/// </summary>
	private void OnSubObjectiveDisplayLinesChanged(object? sender, EventArgs e)
	{
		OnDisplayLinesChanged();
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		if (OverrideDisplayFormatKey != null)
		{
			DisplayLine line = default;
			line.Text = Strings.KeyString(OverrideDisplayFormatKey);
			line.CanFocus = CanFocusDisplayLine;
			line.OnFocused = OnDisplayLineFocused;
			line.State = Completion;
			lines.Add(line);
		}
		else
		{
			for (int i = 0; i < _subObjectives.Count; i++)
			{
				_subObjectives[i].GetDisplayLines(lines, game, Completion);
			}
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 87165671;
	}
}
