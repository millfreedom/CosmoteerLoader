using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Fluids;

/// <summary>
/// Grid used by particle system to keep track of neightbor particles.
/// </summary>
public class HashGrid
{
	private Dictionary<ulong, List<FluidParticle>> _hash = new Dictionary<ulong, List<FluidParticle>>();

	private Stack<List<FluidParticle>> _bucketPool = new Stack<List<FluidParticle>>();

	public float GridSize { get; set; }

	public HashGrid()
	{
		GridSize = 1f;
	}

	private static ulong HashKey(int x, int y)
	{
		return (ulong)((x * 2185031351u) ^ (y * 4232417593u));
	}

	private ulong HashKey(Vector2 position)
	{
		return HashKey((int)Mathx.Floor(position.X / GridSize), (int)Mathx.Floor(position.Y / GridSize));
	}

	public void Clear()
	{
		foreach (KeyValuePair<ulong, List<FluidParticle>> pair in _hash)
		{
			pair.Value.Clear();
			_bucketPool.Push(pair.Value);
		}
		_hash.Clear();
	}

	public void Add(FluidParticle particle)
	{
		ulong key = HashKey(particle.Position);
		if (!_hash.TryGetValue(key, out List<FluidParticle> bucket))
		{
			bucket = ((_bucketPool.Count <= 0) ? new List<FluidParticle>() : _bucketPool.Pop());
			_hash.Add(key, bucket);
		}
		bucket.Add(particle);
	}

	public void Find(ref Vector2 position, List<FluidParticle> neighbours)
	{
		int ix = (int)Mathx.Floor(position.X / GridSize);
		int iy = (int)Mathx.Floor(position.Y / GridSize);
		for (int x = ix - 1; x <= ix + 1; x++)
		{
			for (int y = iy - 1; y <= iy + 1; y++)
			{
				ulong key = HashKey(x, y);
				if (!_hash.TryGetValue(key, out List<FluidParticle> bucket))
				{
					continue;
				}
				for (int i = 0; i < bucket.Count; i++)
				{
					if (bucket[i] != null)
					{
						neighbours.Add(bucket[i]);
					}
				}
			}
		}
	}
}
