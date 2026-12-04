using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// The base class for mission objectives.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class Objective : Mission.IObjectiveMembers, IGenericSerializable
{
	/// <summary>
	/// Stores information about a single objective line to display on the HUD and in the mission log.
	/// </summary>
	public struct DisplayLine
	{
		public ITextProvider Text;

		public CompletionState State;

		public Func<GameRoot, bool>? CanFocus;

		public Action<GameRoot>? OnFocused;
	}

	/// <summary>
	/// Specifies how multiple sub-objective tiers should be combined.
	/// </summary>
	public enum TierCombine
	{
		/// <summary>
		/// The tier of the parent objective will be the full range of sub-objective tiers.
		/// </summary>
		Range,
		/// <summary>
		/// The tier of the parent objective should be the maximum of the sub-objectives.
		/// </summary>
		Max,
		/// <summary>
		/// The tier of the parent objective should be calculated by combining the approximate ship values of each sub-objective tiers
		/// and adding them up to produce the parent objective's tier.
		/// </summary>
		ValueSum,
		/// <summary>
		/// The tier should not be combined.
		/// </summary>
		None
	}

	[Serialize(Optional = true, Alias = "Rewards")]
	private List<Reward>? _rewards;

	/// <summary>
	/// Gets the mission containing this objective.
	/// This will only be set while registered.
	/// </summary>
	public Mission? Mission { get; private set; }

	/// <summary>
	/// Gets whether this objective is currently registered for game events.
	/// </summary>
	[MemberNotNullWhen(true, "Mission")]
	public bool IsRegistered
	{
		[MemberNotNullWhen(true, "Mission")]
		get
		{
			return Mission != null;
		}
	}

	/// <summary>
	/// Gets or sets whether the display lines should be disabled.
	/// </summary>
	public bool DisableDisplayLines { get; set; }

	/// <summary>
	/// Gets whether this objective is currently active. (Progress can be made on it.)
	/// </summary>
	[field: Serialize(Alias = "IsActive", Optional = true)]
	public bool IsActive
	{
		get;
		protected set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					Activated?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					Deactivated?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets the current completion state of this objective.
	/// </summary>
	[field: Serialize(Alias = "Completion", Optional = true)]
	public CompletionState Completion
	{
		get;
		protected set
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
	/// Gets the list of rewards to be given to the player upon completion of this mission.
	/// </summary>
	public IReadOnlyList<Reward>? Rewards => _rewards;

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public abstract string ScriptTypeName { get; }

	/// <summary>
	/// Called when this objective becomes active. (Progress can be made on it.)
	/// </summary>
	public event EventHandler<EventArgs>? Activated;

	/// <summary>
	/// Called when this objective becomes inactive. (Progress can not be made on it.)
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated;

	/// <summary>
	/// Called when this objective becomes completed and should count towards overall mission completion.
	/// </summary>
	public event EventHandler<EventArgs>? Completed;

	/// <summary>
	/// Called when this objective becomes failed and thus the whole mission might be failed.
	/// </summary>
	public event EventHandler<EventArgs>? Failed;

	/// <summary>
	/// Called when this objective's display lines have changed and need to be updated.
	/// </summary>
	public event EventHandler<EventArgs>? DisplayLinesChanged;

	/// <summary>
	/// Adds the specified reward for completion this mission.
	/// </summary>
	public void AddReward(Reward r)
	{
		if (r == null)
		{
			throw new ArgumentNullException("r");
		}
		if (_rewards == null)
		{
			_rewards = new List<Reward>();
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
		_rewards?.Remove(r);
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		GetTypeIntegrityHash().GetIntegrityHash(iHash);
		IsActive.GetIntegrityHash(iHash);
		Completion.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public abstract Range<int>? GetTierRange(SimRoot curSim);

	/// <summary>
	/// Checks if we are allowed to display our line, and if so, calls GetDisplayLinesImpl.
	/// </summary>
	public void GetDisplayLines(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		if (!DisableDisplayLines)
		{
			GetDisplayLinesImpl(lines, game, parentState);
		}
	}

	/// <summary>
	/// Should be called while display lines for this objective are being displayed to refresh their appearance.
	/// </summary>
	public virtual void RefreshDisplayLines(GameRoot game)
	{
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed for this objective's rewards.
	/// </summary>
	public virtual void GetRewardDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		if (_rewards == null)
		{
			return;
		}
		foreach (Reward r in _rewards)
		{
			r.GetDisplayLines(lines, game, implicitFame);
			if (r is FameReward fr)
			{
				implicitFame?.Remove(fr.MaxFame);
			}
		}
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public virtual bool CanFocusDisplayLine(GameRoot game)
	{
		return false;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public virtual void OnDisplayLineFocused(GameRoot game)
	{
	}

	/// <summary>
	/// Returns the amount of time remaining to complete this objective.
	/// </summary>
	public virtual Time? GetTimeRemaining(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public virtual bool CheckExpired(GameRoot game)
	{
		return Completion == CompletionState.Failed;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public virtual MapNode? GetFirstMapNode(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Returns the closest galaxy MapNode associated with this objective, or null if this objective doesn't have a location.
	/// </summary>
	public virtual MapNode? GetClosestMapNode(GameRoot game, out float closestDist)
	{
		MapNode node = GetFirstMapNode(game);
		closestDist = ((node != null) ? game.Map.Nodes.FindDistanceTo(node, requireJumpable: true) : float.PositiveInfinity);
		return node;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public virtual Circle? GetAreaLocation(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Returns whether missions with this objective should be prioritized on the HUD.
	/// </summary>
	public virtual bool PrioritizeOnHud(GameRoot game)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public virtual bool IsShipAssociated(MetaShip ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public virtual bool IsPOIAssociated(POIDoodad poi)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified MapNode is associated with this objective.
	/// </summary>
	public virtual bool IsMapNodeAssociated(MapNode node)
	{
		return GetFirstMapNode(node.Game) == node;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public virtual void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
	}

	/// <summary>
	/// Fills the specified dictionary with the amount of fame implicitly rewarded by this objective for each possible maximum fame value.
	/// </summary>
	/// <param name="implicitFame">A dictionary mapping maximum fame to earned fame for that maximum fame. May already have some fame in it which should be considered when updating it.</param>
	public virtual void GetImplicitFameReward(GameRoot game, Dictionary<int, int> implicitFame)
	{
	}

	/// <summary>
	/// Fills the specified set with the allegiance indexes of the enemies that the player must fight for this objective.
	/// </summary>
	public virtual void GetEnemyAllegiances(SimRoot sim, HashSet<int> enemyAllegiances)
	{
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.ReflectiveWrite(this, progressTracker, member);
	}

	/// <summary>
	/// Returns whether this objective or any of its sub-objectives match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public virtual bool HasObjective(Predicate<Objective> condition, bool activeOnly = false)
	{
		return condition(this);
	}

	/// <summary>
	/// Gets the objectives or any of its sub-objectives that match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public virtual void GetObjectives<TObjective>(List<TObjective> objectives, Predicate<Objective>? condition = null, bool activeOnly = false) where TObjective : Objective
	{
		if (this is TObjective self && (condition == null || condition(self)))
		{
			objectives.Add(self);
		}
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public virtual bool OverridePrereqs(GameRoot game)
	{
		return Completion == CompletionState.Completed;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	void Mission.IObjectiveMembers.RegisterEvents(GameRoot game, Mission m)
	{
		Mission = m;
		RegisterEvents(game, SerialState.CurrentOperation != null);
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	void Mission.IObjectiveMembers.UnregisterEvents(GameRoot game)
	{
		UnregisterEvents(game);
		Mission = null;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected virtual void RegisterEvents(GameRoot game, bool isLoading)
	{
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected virtual void UnregisterEvents(GameRoot game)
	{
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected virtual void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
	}

	/// <summary>
	/// Should be called by subclasses when the GetObjectiveDisplayLines() method should be called again.
	/// </summary>
	protected void OnDisplayLinesChanged()
	{
		DisplayLinesChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Can be called by subclasses as a convenient way of completing, deactivating, giving rewards, and refreshing the display lines of this objective.
	/// </summary>
	protected virtual void Complete()
	{
		IsActive = false;
		Completion = CompletionState.Completed;
		OnDisplayLinesChanged();
		if (_rewards == null || Mission == null)
		{
			return;
		}
		foreach (Reward r in _rewards)
		{
			r.GiveReward(Mission.Game);
		}
	}

	/// <summary>
	/// Can be called by subclasses as a convenient way of failing, deactivating, and refreshing the display lines of this objective.
	/// Because it is deactivated, this can cause the entire mission (or parent objective) to fail.
	/// </summary>
	protected virtual void Fail()
	{
		IsActive = false;
		Completion = CompletionState.Failed;
		OnDisplayLinesChanged();
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected abstract int GetTypeIntegrityHash();

	/// <summary>
	/// Combines the specified tier ranges according to the specified mode.
	/// </summary>
	protected void CombineTiers(GameRoot game, ref Range<int>? existingTierRange, Range<int>? newTierRange, TierCombine mode, ref Range<int> valueAccumulator)
	{
		if (!newTierRange.HasValue)
		{
			return;
		}
		Range<int> newRange = newTierRange.GetValueOrDefault();
		if (mode == TierCombine.None)
		{
			return;
		}
		Range<int>? range = existingTierRange;
		if (range.HasValue)
		{
			Range<int> existingRange = range.GetValueOrDefault();
			switch (mode)
			{
			case TierCombine.Range:
				existingTierRange = new Range<int>(Mathx.Min(existingRange.Min, newRange.Min), Mathx.Max(existingRange.Max, newRange.Max));
				break;
			case TierCombine.Max:
				existingTierRange = new Range<int>(Mathx.Max(existingRange.Min, newRange.Min), Mathx.Max(existingRange.Max, newRange.Max));
				break;
			case TierCombine.ValueSum:
			{
				if (!(game.Mode is CareerGameModeManager gameMode))
				{
					throw new InvalidOperationException("Cannot combine tiers using ValueSum when not in career mode.");
				}
				int overhead = gameMode.Rules.Gui.TierValueCombineOverhead;
				valueAccumulator.Min += gameMode.Rules.Gui.TierValueMaximums[newRange.Min - 1] - overhead;
				valueAccumulator.Max += gameMode.Rules.Gui.TierValueMaximums[newRange.Max - 1] - overhead;
				existingTierRange = new Range<int>(gameMode.GetEstimatedTier(valueAccumulator.Min + overhead), gameMode.GetEstimatedTier(valueAccumulator.Max + overhead));
				break;
			}
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
			return;
		}
		existingTierRange = newTierRange;
		if (mode == TierCombine.ValueSum)
		{
			if (!(game.Mode is CareerGameModeManager gameMode2))
			{
				throw new InvalidOperationException("Cannot combine tiers using ValueSum when not in career mode.");
			}
			int overhead2 = gameMode2.Rules.Gui.TierValueCombineOverhead;
			valueAccumulator.Min += gameMode2.Rules.Gui.TierValueMaximums[newRange.Min - 1] - overhead2;
			valueAccumulator.Max += gameMode2.Rules.Gui.TierValueMaximums[newRange.Max - 1] - overhead2;
		}
	}
}
