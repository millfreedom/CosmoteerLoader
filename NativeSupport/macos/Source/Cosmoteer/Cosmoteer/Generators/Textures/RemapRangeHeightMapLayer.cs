using System;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A heightmap generator layer that remaps a range of existing height values to a different range of height values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RemapRange")]
[ReflectiveEditing(Explicit = true)]
internal class RemapRangeHeightMapLayer : HeightMapLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public Range<float> InputRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> OutputRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[Editable]
	public bool ClampInputValue;

	[Serialize(Optional = true)]
	[Editable]
	public bool ClampOutputValue;

	[Serialize(Optional = true)]
	[Editable]
	public bool IgnoreOutsideInputRange;

	/// <summary>
	/// Sets defaults.
	/// </summary>
	public RemapRangeHeightMapLayer()
	{
		BlendMode = HeightMapLayerBlendMode.Replace;
	}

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
		void _ApplyRow(int y2)
		{
			for (int x = 0; x < heightmap.Width; x++)
			{
				float value = heightmap[x, y2];
				if (!IgnoreOutsideInputRange || (!(value < InputRange.Min) && !(value > InputRange.Max)))
				{
					float t = (ClampInputValue ? Mathx.InverseLerp(InputRange, value) : Mathx.UnclampedInverseLerp(InputRange, value));
					value = (ClampOutputValue ? Mathx.Lerp(OutputRange, t) : Mathx.UnclampedLerp(OutputRange, t));
					ApplyValue(value, heightmap, x, y2);
				}
			}
		}
	}
}
