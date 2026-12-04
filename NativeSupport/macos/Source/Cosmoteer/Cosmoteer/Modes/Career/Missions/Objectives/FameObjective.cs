using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective that requires the player to reach a particular fame score.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Fame")]
internal class FameObjective : Objective
{
	/// <summary>
	/// Spawns fame mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Fame")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize]
		[PortableHash]
		public int Fame;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? Tier;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			invalid = false;
			return new FameObjective(Fame, Tier);
		}
	}

	/// <summary>
	/// Gets the amount of fame that the player must reach to complete this objective.
	/// </summary>
	[Serialize]
	public int Fame { get; private set; }

	/// <summary>
	/// Gets the danger tier to associate with this objective, if any.
	/// </summary>
	[Serialize(Optional = true)]
	public int? Tier { get; private set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "Fame";

	/// <summary>
	/// Creates a new FameObjective that requires the player to reach the specified fame score.
	/// </summary>
	public FameObjective(int fame, int? tier)
	{
		Fame = fame;
		Tier = tier;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Fame.GetIntegrityHash(iHash);
		(Tier ?? (-1)).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		return Tier;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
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
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["target_fame"] = Fame;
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
		if (game.Mode is CareerGameModeManager gameMode)
		{
			return gameMode.PlayerFame >= Fame;
		}
		return false;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		game.EventHub.PlayerFameChanged += OnPlayerFameChanged;
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		game.EventHub.PlayerFameChanged -= OnPlayerFameChanged;
	}

	/// <summary>
	/// Will be called when a player's fame has changed.
	/// </summary>
	private void OnPlayerFameChanged(object? sender, ValueChangedEventArgs<int> e)
	{
		if (e.NewValue >= Fame)
		{
			Complete();
		}
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		DisplayLine line = default;
		line.Text = Strings.KeyStringFmt("Objectives/ReachFameFmt", Fame);
		line.State = Completion;
		line.CanFocus = null;
		line.OnFocused = null;
		lines.Add(line);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 3687415;
	}
}
