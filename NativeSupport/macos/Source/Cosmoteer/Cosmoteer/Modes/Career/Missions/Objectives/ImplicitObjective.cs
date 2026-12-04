using System;
using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective that is always implicitly completed, never displayed, and is only used for tier/rewards calculation purposes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Implicit")]
internal class ImplicitObjective : AnyOrderObjective
{
	/// <summary>
	/// Spawns implicit mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Implicit")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public new class Spawner : AnyOrderObjective.Spawner
	{
		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			ImplicitObjective ret = new ImplicitObjective(CreateSubObjectives(sim, mission, rand, objects, loc, out invalid));
			ret.TierCombineMode = TierCombineMode;
			ret.TierOffset = TierOffset;
			return ret;
		}
	}

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "Implicit";

	/// <summary>
	/// Creates a new ImplicitObjective.
	/// </summary>
	public ImplicitObjective(IEnumerable<Objective?> subObjectives)
		: base(subObjectives)
	{
		Completion = CompletionState.Completed;
	}

	/// <summary>
	/// Reads an ImplicitObjective from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ImplicitObjective(GenericSerialReader reader)
		: base(reader)
	{
		Completion = CompletionState.Completed;
	}

	/// <summary>
	/// Should be called while display lines for this objective are being displayed to refresh their appearance.
	/// </summary>
	public override void RefreshDisplayLines(GameRoot game)
	{
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed for this objective's rewards.
	/// </summary>
	public override void GetRewardDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
	}

	/// <summary>
	/// Returns the amount of time remaining to complete this objective.
	/// </summary>
	public override Time? GetTimeRemaining(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Returns the closest galaxy MapNode associated with this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetClosestMapNode(GameRoot game, out float closestDist)
	{
		closestDist = 0f;
		return null;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public override Circle? GetAreaLocation(GameRoot game)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public override bool IsPOIAssociated(POIDoodad poi)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified MapNode is associated with this objective.
	/// </summary>
	public override bool IsMapNodeAssociated(MapNode node)
	{
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
	}

	/// <summary>
	/// Fills the specified dictionary with the amount of fame implicitly rewarded by this objective for each possible maximum fame value.
	/// </summary>
	/// <param name="implicitFame">A dictionary mapping maximum fame to earned fame for that maximum fame. May already have some fame in it which should be considered when updating it.</param>
	public override void GetImplicitFameReward(GameRoot game, Dictionary<int, int> implicitFame)
	{
	}

	/// <summary>
	/// Fills the specified set with the allegiance indexes of the enemies that the player must fight for this objective.
	/// </summary>
	public override void GetEnemyAllegiances(SimRoot sim, HashSet<int> enemyAllegiances)
	{
	}

	/// <summary>
	/// Returns whether this objective or any of its sub-objectives match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public override bool HasObjective(Predicate<Objective> condition, bool activeOnly = false)
	{
		return false;
	}

	/// <summary>
	/// Gets the objectives or any of its sub-objectives that match the specified condition.
	/// </summary>
	/// <param name="activeOnly">If true, then only currently-active objectives will be considered.</param>
	public override void GetObjectives<TObjective>(List<TObjective> objectives, Predicate<Objective>? condition = null, bool activeOnly = false)
	{
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		return true;
	}

	/// <summary>
	/// Can be called by subclasses as a convenient way of failing, deactivating, and refreshing the display lines of this objective.
	/// Because it is deactivated, this can cause the entire mission (or parent objective) to fail.
	/// </summary>
	protected override void Fail()
	{
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 3648617;
	}
}
