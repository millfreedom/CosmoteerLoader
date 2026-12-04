using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that uses perlin noise to generate a heightmap and then uses that heightmap to generate a normal map.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PerlinNormals")]
[ReflectiveEditing(Explicit = true)]
internal class PerlinNormalsTextureLayer : BaseNormalsTextureLayer<object>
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
	/// Gets the value for the specified pixel.
	/// </summary>
	protected override float GetHeight(int x, int y, IntVector2 textureSize, uint seed, object customData)
	{
		float xf = (float)x / (float)textureSize.X;
		float yf = (float)y / (float)textureSize.Y;
		float value = PerlinNoise.GetValue(xf, yf, seed);
		EdgeEffects.ModifyValue(ref value, xf, yf);
		return value;
	}
}
