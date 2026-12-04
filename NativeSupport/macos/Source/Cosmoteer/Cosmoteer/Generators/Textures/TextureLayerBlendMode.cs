namespace Cosmoteer.Generators.Textures;

/// <summary>
/// Specifies how a texture layer should be blended into the previous layer.
/// </summary>
internal enum TextureLayerBlendMode
{
	AlphaBlend,
	Add,
	Subtract,
	Multiply,
	Replace,
	Min,
	Max
}
