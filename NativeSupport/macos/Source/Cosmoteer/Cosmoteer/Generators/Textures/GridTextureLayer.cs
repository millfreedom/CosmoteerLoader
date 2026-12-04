using System;
using System.Collections.Generic;
using System.Threading;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that draws grid lines.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Grid")]
[ReflectiveEditing(Explicit = true)]
internal class GridTextureLayer : TextureLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public int VerticalLines = 10;

	[Serialize(Optional = true)]
	[Editable]
	public int HorizontalLines = 10;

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
		for (int i = 0; i < VerticalLines; i++)
		{
			int x = i * td.PixelSize.X / VerticalLines;
			for (int y = 0; y < td.PixelSize.Y; y++)
			{
				ApplyColor(Color.White, td, clippingMask, x, y);
			}
			if (cancellationToken.IsCancellationRequested)
			{
				return;
			}
		}
		for (int j = 0; j < HorizontalLines; j++)
		{
			int y2 = j * td.PixelSize.Y / HorizontalLines;
			for (int k = 0; k < td.PixelSize.X; k++)
			{
				ApplyColor(Color.White, td, clippingMask, k, y2);
			}
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
	}
}
