using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// A countable objective that increments whenever the debug event fires.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DebugEvent")]
internal class DebugEventObjective : CountableObjective
{
	/// <summary>
	/// Spawns debug event mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DebugEvent")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize]
		[PortableHash]
		public Range<int> EventCount;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			int count = rand.Int32(EventCount);
			invalid = false;
			return new DebugEventObjective(count);
		}
	}

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "DebugEvent";

	/// <summary>
	/// Creates a new DebugEventObjective with the specified target count.
	/// </summary>
	public DebugEventObjective(int targetCount)
	{
		TargetCount = targetCount;
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		return null;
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
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		game.EventHub.DebugEvent += OnDebugEvent;
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		game.EventHub.DebugEvent -= OnDebugEvent;
	}

	/// <summary>
	/// Returns the display text that describes this objective.
	/// (The actual count and target will be appended after it if the TargetCount is greater than 1.)
	/// </summary>
	protected override ITextProvider GetDisplayText(GameRoot game)
	{
		return Strings.KeyString("Objectives/DebugEvent");
	}

	/// <summary>
	/// Called when the player triggers the debug event.
	/// </summary>
	private void OnDebugEvent(object? sender, EventArgs e)
	{
		Count++;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 528174;
	}
}
