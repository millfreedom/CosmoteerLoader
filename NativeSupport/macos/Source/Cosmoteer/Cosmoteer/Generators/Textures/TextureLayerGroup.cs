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
/// A texture layer that combines multiple sub-layers into a single texture.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "LayerGroup")]
[ReflectiveEditing(Explicit = true)]
internal class TextureLayerGroup : TextureLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public bool ImportClippingMask;

	[Serialize(Optional = true)]
	[Editable]
	public IntColor BaseColor { get; set; } = IntColor.Black;

	[Serialize(ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<TextureLayer?> SubLayers { get; } = new List<TextureLayer>
	{
		new PerlinTextureLayer()
	};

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
		TextureData td2 = new TextureData(td.PixelSize);
		try
		{
			using UnmanagedFast2DArray<byte> clippingMask2 = new UnmanagedFast2DArray<byte>(clippingMask.Width, clippingMask.Height);
			td2.Clear(BaseColor);
			if (cancellationToken.IsCancellationRequested)
			{
				return;
			}
			if (ImportClippingMask)
			{
				clippingMask2.CopyFrom(clippingMask);
			}
			else
			{
				clippingMask2.Clear();
			}
			if (cancellationToken.IsCancellationRequested)
			{
				return;
			}
			for (int i = 0; i < SubLayers.Count; i++)
			{
				TextureLayer layer = SubLayers[i];
				if (layer != null && layer.Enabled)
				{
					layer.ApplyTo(td2, clippingMask2, seed, cancellationToken, multiThreaded, heightmaps);
				}
				if (cancellationToken.IsCancellationRequested)
				{
					return;
				}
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
		}
		finally
		{
			if (td2 != null)
			{
				((IDisposable)td2).Dispose();
			}
		}
		void _ApplyRow(int y2)
		{
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				ApplyColor(td2[x, y2], td, clippingMask, x, y2);
			}
		}
	}
}
