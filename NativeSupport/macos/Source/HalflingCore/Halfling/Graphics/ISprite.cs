using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Extends the IMaterial interface to provide color, size, and uv rectangle properties.
/// </summary>
[DeserializeAs(typeof(Sprite))]
[ReflectiveSerialization(Explicit = true)]
public interface ISprite : IMaterial
{
	/// <summary>
	/// Gets the vertex color of the sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	Color VertexColor { get; }

	/// <summary>
	/// Gets the size of the sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	Vector2 Size { get; }

	/// <summary>
	/// Gets the UV coordinates on Texture of the sprite.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	Rect UVRect { get; }
}
