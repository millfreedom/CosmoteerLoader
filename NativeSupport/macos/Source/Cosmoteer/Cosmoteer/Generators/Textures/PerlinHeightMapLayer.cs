using System;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A heightmap generator layer that is created using perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Perlin")]
[ReflectiveEditing(Explicit = true)]
internal class PerlinHeightMapLayer : HeightMapLayer
{
	[Serialize(ReadContentOnly = true)]
	[Editable]
	public PerlinNoise2D PerlinNoise { get; } = new PerlinNoise2D
	{
		GridSize = new Vector2(4f, 4f)
	};

	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable]
	public PerlinNoiseEdgeEffects EdgeEffects { get; } = new PerlinNoiseEdgeEffects();

	/// <summary>
	/// Applies this layer onto the existing contents of the specified heightmap.
	/// </summary>
	public override void ApplyTo(Fast2DArray<float> heightmap, uint seed, CancellationToken cancellationToken, bool multithreaded)
	{
		if (heightmap == null)
		{
			throw new ArgumentNullException("heightmap");
		}
		if (multithreaded)
		{
			ParallelOptions po = new ParallelOptions();
			po.CancellationToken = cancellationToken;
			Parallel.For(0, heightmap.Height, po, _ApplyRow);
			return;
		}
		for (int y = 0; y < heightmap.Height; y++)
		{
			_ApplyRow(y);
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
		void _ApplyRow(int num)
		{
			float yf = (float)num / (float)heightmap.Height;
			for (int x = 0; x < heightmap.Width; x++)
			{
				float xf = (float)x / (float)heightmap.Width;
				float value = PerlinNoise.GetValue(xf, yf, seed);
				EdgeEffects.ModifyValue(ref value, xf, yf);
				ApplyValue(value, heightmap, x, num);
			}
		}
	}
}
