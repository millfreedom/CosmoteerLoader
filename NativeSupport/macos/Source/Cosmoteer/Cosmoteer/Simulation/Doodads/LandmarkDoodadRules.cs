using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Stasis;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a landmark doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Landmark")]
[ReflectivePortableHashing(Explicit = true)]
internal class LandmarkDoodadRules : ShipDoodadRules
{
	/// <summary>
	/// Contains dynamic parameters for landmark doodads.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "Landmark")]
	public new class Parameters : ShipDoodadRules.Parameters
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public bool HideUntilDiscovered;
	}

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsFtlPoint;

	/// <summary>
	/// Reads a LandmarkDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public LandmarkDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Reads a parameters object from the specified reader.
	/// </summary>
	public override Parameters ReadParameters(GenericSerialReader reader)
	{
		return reader.Read<Parameters>();
	}

	/// <summary>
	/// Creates and returns any special components that should be added to the StasisSpawner's SceneNode.
	/// </summary>
	public override IEnumerable<SceneComponent> CreateStasisSpawnerComponents(SimRoot sim, StasisDoodadSpawner spawner, DoodadParameters? parameters)
	{
		StasisLandmark stasisLandmark = new StasisLandmark(spawner, DescriptionKey, null, IsFtlPoint);
		Parameters parameters2 = (Parameters)parameters;
		stasisLandmark.IsDiscovered = parameters2 == null || !parameters2.HideUntilDiscovered;
		yield return stasisLandmark;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceSpecialShipState(game, Ship, DescriptionKey, (List<SpecialShipComponent> list) =>
		{
			list.Add(new Landmark(ID));
		})
		{
			Allegiance = Allegiance
		};
	}

	/// <summary>
	/// Will be called when the spawned ship should be configured with any thing special required by this doodad type.
	/// </summary>
	protected override void ConfigureSpawnedShip(SimRoot sim, Ship ship, Rand rand, DoodadParameters? parameters)
	{
		base.ConfigureSpawnedShip(sim, ship, rand, parameters);
		Landmark landmark = CreateLandmarkComponent(sim, ship, parameters);
		Parameters parameters2 = (Parameters)parameters;
		landmark.IsDiscovered = parameters2 == null || !parameters2.HideUntilDiscovered;
		ship.AddSpecialComponent(landmark);
	}

	/// <summary>
	/// Creates the Landmark component for the spawned ship.
	/// </summary>
	protected virtual Landmark CreateLandmarkComponent(SimRoot sim, Ship ship, DoodadParameters? parameters)
	{
		return new Landmark(ID);
	}
}
