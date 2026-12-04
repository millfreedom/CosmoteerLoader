using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Manages all of the TierField in a career mode game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class TierFieldManager
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly List<Vector2> _fieldOrigins = new List<Vector2>();

	[Serialize(Optional = true)]
	private bool _needsSort = true;

	public SimRoot Sim { get; }

	public GameRoot? Game => Sim.Game;

	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	public TierFieldManager(SimRoot sim)
	{
		Sim = sim;
	}

	public void Add(Vector2 loc)
	{
		_fieldOrigins.Add(loc);
		_needsSort = true;
	}

	/// <summary>
	/// Gets the danger tier of the specified location with in the specified SimRoot, as determined by its tier fields.
	/// </summary>
	public int GetTier(Vector2 loc)
	{
		CareerGameModeManager.MapNodeData data = GameMode.GetMapNodeData(Sim.MapNode);
		Range<int> tierRange = data.TierRange ?? throw new InvalidOperationException("Can only use tier fields with nodes that have a tier range.");
		if (_needsSort)
		{
			SortOrigins(_fieldOrigins, data.SpawnPoint);
			_needsSort = false;
		}
		int tierCount = tierRange.Max - tierRange.Min + 1;
		if (tierCount == _fieldOrigins.Count)
		{
			float bestSqrDist = float.PositiveInfinity;
			int bestTier = -1;
			for (int i = 0; i < _fieldOrigins.Count; i++)
			{
				float dd = _fieldOrigins[i].DistanceSquaredTo(in loc);
				if (dd < bestSqrDist)
				{
					bestSqrDist = dd;
					bestTier = i + tierRange.Min;
				}
			}
			return bestTier;
		}
		double totalT = 0.0;
		double totalWeight = 0.0;
		for (int j = 0; j < _fieldOrigins.Count; j++)
		{
			double t = (double)j / (double)(_fieldOrigins.Count - 1);
			double d = Mathx.Max(loc.DistanceTo(_fieldOrigins[j]), 1.0);
			double weight = 1.0 / d.Squared();
			totalT += t * weight;
			totalWeight += weight;
		}
		double avgT = totalT / totalWeight;
		return Mathx.Clamp(tierRange.Min + (int)((double)(tierRange.Max - tierRange.Min + 1) * avgT), tierRange);
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_needsSort.GetIntegrityHash(iHash);
		_fieldOrigins.Count.GetIntegrityHash(iHash);
		foreach (Vector2 location in _fieldOrigins)
		{
			location.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Sorts the specified tier field origins to create a reasonable progression path through the solar system starting
	/// from the specified spawn point.
	/// </summary>
	private void SortOrigins(List<Vector2> origins, Vector2 spawnPoint)
	{
		int count = origins.Count;
		List<Vector2> available = new List<Vector2>(origins);
		origins.Clear();
		while (available.Count > 0)
		{
			Vector2 closest = _TakeClosestAvailable(spawnPoint);
			origins.Add(closest);
			spawnPoint = closest;
		}
		Vector2 _TakeClosestAvailable(Vector2 closestTo)
		{
			Vector2 ret = available.MinBy((Vector2 p) => p.DistanceSquaredTo(in closestTo));
			available.Remove(ret);
			return ret;
		}
	}
}
