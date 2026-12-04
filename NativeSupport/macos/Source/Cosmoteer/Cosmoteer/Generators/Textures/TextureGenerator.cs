using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// Generates random textures using individual layer generators.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class TextureGenerator
{
	/// <summary>
	/// The sample mode of the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public TextureSampleMode SampleMode { get; set; } = App.Graphics.Textures.DefaultSampleMode;

	/// <summary>
	/// The base color of the texture before the layers are applied.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public IntColor BaseColor { get; set; } = IntColor.Black;

	/// <summary>
	/// The layers that are used to generate the texture.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<TextureLayer?> Layers { get; } = new List<TextureLayer>();

	/// <summary>
	/// Generates a texture using the specified seed.
	/// </summary>
	public Texture Generate(IntVector2 size, uint seed, bool multiThreaded = true, int mipLevels = 1, CompressionFormat compression = CompressionFormat.None, PerformanceMode perfMode = PerformanceMode.Immutable, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		return Generate(size, seed, default, multiThreaded, mipLevels, compression, perfMode, heightmaps);
	}

	/// <summary>
	/// Generates a texture using the specified seed.
	/// </summary>
	public Texture? Generate(IntVector2 size, uint seed, CancellationToken cancellationToken, bool multiThreaded = true, int mipLevels = 1, CompressionFormat compression = CompressionFormat.None, PerformanceMode perfMode = PerformanceMode.Immutable, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		using TextureData td = new TextureData(size);
		using UnmanagedFast2DArray<byte> clippingMask = new UnmanagedFast2DArray<byte>(size.X, size.Y);
		td.Clear(BaseColor);
		clippingMask.Clear();
		if (cancellationToken.IsCancellationRequested)
		{
			return null;
		}
		for (int i = 0; i < Layers.Count; i++)
		{
			TextureLayer layer = Layers[i];
			if (layer != null && layer.Enabled)
			{
				layer.ApplyTo(td, clippingMask, seed, cancellationToken, multiThreaded, heightmaps);
			}
			if (cancellationToken.IsCancellationRequested)
			{
				return null;
			}
		}
		if (mipLevels != 1)
		{
			td.CreateMipmaps(mipLevels);
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return null;
		}
		td.Compress(compression);
		if (cancellationToken.IsCancellationRequested)
		{
			return null;
		}
		return App.Graphics.Textures.Create(td, SampleMode, TextureUVMode.Clamp, TextureUVMode.Clamp, perfMode);
	}
}
