using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// Generates random heightmaps using individual layer generators.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class HeightMapGenerator
{
	/// <summary>
	/// the name of the generated heightmap.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Whether the heightmap should be generated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// The base value of the heightmap before the layers are applied.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float BaseValue { get; set; }

	/// <summary>
	/// The layers that are used to generate the heightmap.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<HeightMapLayer?> Layers { get; } = new List<HeightMapLayer>();

	/// <summary>
	/// Generates a heightmap using the specified seed.
	/// </summary>
	public Fast2DArray<float> Generate(IntVector2 size, uint seed, bool multiThreaded = true)
	{
		return Generate(size, seed, default, multiThreaded);
	}

	/// <summary>
	/// Generates a heightmap using the specified seed.
	/// </summary>
	public Fast2DArray<float>? Generate(IntVector2 size, uint seed, CancellationToken cancellationToken, bool multiThreaded = true)
	{
		Fast2DArray<float> ret = new Fast2DArray<float>(size.X, size.Y);
		if (!BaseValue.Equals(0f))
		{
			if (multiThreaded)
			{
				ParallelOptions po = new ParallelOptions();
				po.CancellationToken = cancellationToken;
				Parallel.For(0, size.Y, po, _SetRow);
			}
			else
			{
				for (int y = 0; y < size.Y; y++)
				{
					_SetRow(y);
					if (cancellationToken.IsCancellationRequested)
					{
						return null;
					}
				}
			}
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return null;
		}
		for (int i = 0; i < Layers.Count; i++)
		{
			HeightMapLayer layer = Layers[i];
			if (layer != null && layer.Enabled)
			{
				layer.ApplyTo(ret, seed, cancellationToken, multiThreaded);
			}
			if (cancellationToken.IsCancellationRequested)
			{
				return null;
			}
		}
		return ret;
		void _SetRow(int y2)
		{
			for (int x = 0; x < size.X; x++)
			{
				ret[x, y2] = BaseValue;
			}
		}
	}

	/// <summary>
	/// Returns the name of this planet layer.
	/// </summary>
	public override string ToString()
	{
		if (string.IsNullOrWhiteSpace(Name))
		{
			return GetType().Name;
		}
		return Name;
	}
}
