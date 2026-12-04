using System.Collections.Generic;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that converts a heightmap to a normal map.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "HeightmapToNormals")]
[ReflectiveEditing(Explicit = true)]
internal class HeightMapToNormalsTextureLayer : BaseNormalsTextureLayer<Fast2DArray<float>?>
{
	[Serialize(Optional = true)]
	[Editable]
	public float HeightExponent = 1f;

	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string HeightMapName { get; set; } = "";

	/// <summary>
	/// Returns the custom data to pass into the GetValue method.
	/// </summary>
	protected override Fast2DArray<float>? GetCustomData(IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (heightmaps != null && heightmaps.TryGetValue(HeightMapName, out Fast2DArray<float> heightmap))
		{
			return heightmap;
		}
		return null;
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected override float GetHeight(int x, int y, IntVector2 textureSize, uint seed, Fast2DArray<float>? heightmap)
	{
		return Mathx.Pow((heightmap != null) ? heightmap[x, y] : 0f, HeightExponent);
	}
}
