using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that simply draws a solid color.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SolidColor")]
[ReflectiveEditing(Explicit = true)]
internal class SolidColorTextureLayer : TextureLayer
{
	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public override void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (td == null)
		{
			throw new ArgumentNullException("td");
		}
		if (clippingMask == null)
		{
			throw new ArgumentNullException("clippingMask");
		}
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
		void _ApplyRow(int y2)
		{
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				ApplyColor(Color.White, td, clippingMask, x, y2);
			}
		}
	}
}
