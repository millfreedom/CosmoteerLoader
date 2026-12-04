using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that maps perlin noise values to a color range.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Perlin")]
[ReflectiveEditing(Explicit = true)]
internal class PerlinTextureLayer : BaseValueMapTextureLayer<object>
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
	/// Creates a new default-initialized PerlinTextureLayer.
	/// </summary>
	public PerlinTextureLayer()
	{
	}

	/// <summary>
	/// Reads a PerlinTextureLayer from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public PerlinTextureLayer(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected override float GetValue(int x, int y, IntVector2 textureSize, uint seed, object customData)
	{
		float xf = (float)x / (float)textureSize.X;
		float yf = (float)y / (float)textureSize.Y;
		float value = PerlinNoise.GetValue(xf, yf, seed);
		EdgeEffects.ModifyValue(ref value, xf, yf);
		return value;
	}
}
