using System.Collections.Generic;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that maps heightmap values to a color range.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Heightmap")]
[ReflectiveEditing(Explicit = true)]
internal class HeightMapTextureLayer : BaseValueMapTextureLayer<Fast2DArray<float>?>
{
	[Serialize(Optional = true)]
	[Editable]
	public float HeightExponent = 1f;

	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string HeightMapName { get; set; } = "";

	/// <summary>
	/// Creates a new default-initialized HeightMapTextureLayer.
	/// </summary>
	public HeightMapTextureLayer()
	{
	}

	/// <summary>
	/// Reads a HeightMapTextureLayer from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public HeightMapTextureLayer(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected override float GetValue(int x, int y, IntVector2 textureSize, uint seed, Fast2DArray<float>? heightmap)
	{
		return Mathx.Pow((heightmap != null) ? heightmap[x, y] : 0f, HeightExponent);
	}

	/// <summary>
	/// Returns the custom data to pass into the GetValue method.
	/// </summary>
	protected override Fast2DArray<float>? GetCustomData(IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (heightmaps != null)
		{
			heightmaps.TryGetValue(HeightMapName, out Fast2DArray<float> ret);
			return ret;
		}
		return null;
	}
}
