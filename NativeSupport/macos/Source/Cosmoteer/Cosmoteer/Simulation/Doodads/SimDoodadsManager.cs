using System;
using System.Collections;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Halfling.Geometry;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Manages all of the doodads currently in the simulation.
/// </summary>
internal class SimDoodadsManager : SimComponent, IReadOnlyCollection<Doodad>, IEnumerable<Doodad>, IEnumerable, PlanetDoodad.ISimDoodadsManagerMembers
{
	private readonly List<Doodad> _doodads = new List<Doodad>();

	private readonly Dictionary<ObjectID, Doodad> _doodadsByID = new Dictionary<ObjectID, Doodad>();

	private readonly List<PlanetDoodad.IPlanetRenderer> _planetsToRenderLower = new List<PlanetDoodad.IPlanetRenderer>();

	private readonly List<PlanetDoodad.IPlanetRenderer> _planetsToRenderUpper = new List<PlanetDoodad.IPlanetRenderer>();

	private readonly List<IAvoidableDoodad> _avoidableDoodads = new List<IAvoidableDoodad>();

	private readonly List<IMinimapDoodad> _minimapDoodads = new List<IMinimapDoodad>();

	/// <summary>
	/// Gets the number of doodads currently in the game.
	/// </summary>
	public int Count => _doodads.Count;

	/// <summary>
	/// Returns the doodad matching the specified ID, or null if there is no such doodad.
	/// </summary>
	public Doodad? this[ObjectID id]
	{
		get
		{
			_doodadsByID.TryGetValue(id, out Doodad ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets a collection of doodads that should be avoided by ships.
	/// </summary>
	public IReadOnlyList<IAvoidableDoodad> AvoidableDoodads => _avoidableDoodads;

	/// <summary>
	/// Gets a collection of doodads that should be rendered on the minimap.
	/// </summary>
	public IReadOnlyList<IMinimapDoodad> MinimapDoodads => _minimapDoodads;

	/// <summary>
	/// Invoked when a ship is about to be added to the game.
	/// </summary>
	public event Action<Doodad>? Adding;

	/// <summary>
	/// Invoked when a ship is added to the game.
	/// </summary>
	public event Action<Doodad>? Added;

	/// <summary>
	/// Invoked when a ship is about to be removed from the game.
	/// </summary>
	public event Action<Doodad>? Removing;

	/// <summary>
	/// Invoked when a ship is removed from the game.
	/// </summary>
	public event Action<Doodad>? Removed;

	/// <summary>
	/// Creates the SimDoodadsManager.
	/// </summary>
	public SimDoodadsManager(SimRoot sim)
		: base(sim)
	{
		sim.Components.Add(this);
		sim.Components.Add(new CustomDrawProxy(-1060, delegate
		{
			DrawPlanets(_planetsToRenderLower);
		}));
		sim.Components.Add(new CustomDrawProxy(5045, delegate
		{
			DrawPlanets(_planetsToRenderUpper);
		}));
	}

	/// <summary>
	/// Generates the integrity hash for all the doodads in the simulation.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_doodads.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _doodads.Count; i++)
		{
			_doodads[i].GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Writes the current state of the game's doodads to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_doodads);
	}

	/// <summary>
	/// Reads the current state of the game's doodads from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Doodad[] doodads = reader.Read<Doodad[]>();
		Doodad[] array = doodads;
		foreach (Doodad doodad in array)
		{
			if (doodad != null)
			{
				Add(doodad);
			}
		}
	}

	/// <summary>
	/// Adds the specified doodad to the game.
	/// </summary>
	public void Add(Doodad doodad)
	{
		if (doodad == null)
		{
			throw new ArgumentNullException("doodad");
		}
		if (doodad.Root != null)
		{
			throw new InvalidOperationException("The specified doodad is already part of another scene.");
		}
		Adding?.Invoke(doodad);
		doodad.Parent = Sim;
		_doodads.Add(doodad);
		_doodadsByID.Add(doodad.UniqueID, doodad);
		Added?.Invoke(doodad);
	}

	/// <summary>
	/// Removes the specified doodad from the game.
	/// </summary>
	/// <param name="dispose">If true, the doodad will be disposed.</param>
	public void Remove(Doodad doodad, bool dispose)
	{
		if (doodad == null)
		{
			throw new ArgumentNullException("doodad");
		}
		if (doodad.Root != Sim)
		{
			throw new InvalidOperationException("The specified doodad is not part of this scene.");
		}
		Removing?.Invoke(doodad);
		_doodads.Remove(doodad);
		_doodadsByID.Remove(doodad.UniqueID);
		doodad.Parent = null;
		if (dispose)
		{
			doodad.Dispose();
		}
		Removed?.Invoke(doodad);
	}

	/// <summary>
	/// Adds the specified doodad to the list of avoidable doodads.
	/// </summary>
	public void AddAvoidableDoodad(IAvoidableDoodad doodad)
	{
		_avoidableDoodads.Add(doodad);
	}

	/// <summary>
	/// Removes the specified doodad from the list of avoidable doodads.
	/// </summary>
	public void RemoveAvoidableDoodad(IAvoidableDoodad doodad)
	{
		_avoidableDoodads.Remove(doodad);
	}

	/// <summary>
	/// Adds the specified doodad to the list of doodads that should be rendered in the minimap.
	/// </summary>
	public void AddMinimapDoodad(IMinimapDoodad doodad)
	{
		_minimapDoodads.Add(doodad);
	}

	/// <summary>
	/// Removes the specified doodad from the list of doodads that should be rendered in the minimap.
	/// </summary>
	public void RemoveMinimapDoodad(IMinimapDoodad doodad)
	{
		_minimapDoodads.Remove(doodad);
	}

	/// <summary>
	/// Returns en enumerator that iterates through all of the doodads currently in the game.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _doodads.GetEnumerator();
	}

	/// <summary>
	/// Returns en enumerator that iterates through all of the doodads currently in the game.
	/// </summary>
	public IEnumerator<Doodad> GetEnumerator()
	{
		return _doodads.GetEnumerator();
	}

	/// <summary>
	/// Returns whether the specified location should be avoided by objects that care about avoidable doodads using the specified avoidance tags.
	/// </summary>
	public bool ShouldAvoidLocation<TShape>(TShape loc, HashSet<ID<SimObjectSpawner>>? tags, float buffer = 0f) where TShape : IShapeMethods<Circle>
	{
		if (tags == null)
		{
			return false;
		}
		for (int i = 0; i < _avoidableDoodads.Count; i++)
		{
			IAvoidableDoodad d = _avoidableDoodads[i];
			if (d.MatchesTags(tags))
			{
				Circle c = d.WorldCircle.Inflate(buffer);
				if (loc.IntersectsWith(in c))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified location should be avoided by objects that care about avoidable doodads using the specified avoidance tags.
	/// </summary>
	public bool ShouldAvoidLocation<TShape>(TShape loc, float buffer = 0f) where TShape : IShapeMethods<Circle>
	{
		for (int i = 0; i < _avoidableDoodads.Count; i++)
		{
			IAvoidableDoodad d = _avoidableDoodads[i];
			Circle c = d.WorldCircle.Inflate(buffer);
			if (loc.IntersectsWith(in c))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Queues the specified planet for rendering in back-to-front order.
	/// </summary>
	void PlanetDoodad.ISimDoodadsManagerMembers.QueuePlanetRender(PlanetDoodad.IPlanetRenderer planet, PlanetDoodadRules.PlanetRenderStage stage)
	{
		switch (stage)
		{
		case PlanetDoodadRules.PlanetRenderStage.Lower:
			_planetsToRenderLower.Add(planet);
			break;
		case PlanetDoodadRules.PlanetRenderStage.Upper:
			_planetsToRenderUpper.Add(planet);
			break;
		default:
			throw new ArgumentOutOfRangeException("stage", stage, null);
		}
	}

	/// <summary>
	/// Renders the specified planets.
	/// </summary>
	private static void DrawPlanets(List<PlanetDoodad.IPlanetRenderer> planets)
	{
		planets.Sort();
		for (int i = 0; i < planets.Count; i++)
		{
			planets[i].Draw();
		}
		planets.Clear();
	}
}
