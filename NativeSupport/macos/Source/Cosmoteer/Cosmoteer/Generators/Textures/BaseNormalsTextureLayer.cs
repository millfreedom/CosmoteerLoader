using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// The base class for texture generator layers that create normal maps from heights.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal abstract class BaseNormalsTextureLayer<TCustomData> : TextureLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public float HeightFactor { get; set; } = 1f;

	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public sealed override void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (td == null)
		{
			throw new ArgumentNullException("td");
		}
		if (clippingMask == null)
		{
			throw new ArgumentNullException("clippingMask");
		}
		TCustomData customData = GetCustomData(heightmaps);
		if (multiThreaded)
		{
			ParallelOptions po = new ParallelOptions();
			po.CancellationToken = cancellationToken;
			Parallel.For(0, td.PixelSize.Y, po, _ApplyRow);
			return;
		}
		for (int y = 0; y < td.PixelSize.Y; y++)
		{
			_ApplyRow(y);
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
		void _ApplyRow(int num)
		{
			int up = Mathx.Wrap(num - 1, td.PixelSize.Y);
			int down = Mathx.Wrap(num + 1, td.PixelSize.Y);
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				int left = Mathx.Wrap(x - 1, td.PixelSize.X);
				int right = Mathx.Wrap(x + 1, td.PixelSize.X);
				float upH = GetHeight(x, up, td.PixelSize, seed, customData);
				float downH = GetHeight(x, down, td.PixelSize, seed, customData);
				float leftH = GetHeight(left, num, td.PixelSize, seed, customData);
				float rightH = GetHeight(right, num, td.PixelSize, seed, customData);
				Vector3 nrml = new Vector3((rightH - leftH) * HeightFactor, (upH - downH) * HeightFactor, 2f).Normalize();
				Color c = new Color(nrml.X / 2f + 127f / 255f, nrml.Y / 2f + 127f / 255f, nrml.Z / 2f + 127f / 255f);
				ApplyColor(c, td, clippingMask, x, num);
			}
		}
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected abstract float GetHeight(int x, int y, IntVector2 textureSize, uint seed, TCustomData customData);

	/// <summary>
	/// Returns the custom data to pass into the GetValue method.
	/// </summary>
	protected virtual TCustomData GetCustomData(IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		return default;
	}
}
