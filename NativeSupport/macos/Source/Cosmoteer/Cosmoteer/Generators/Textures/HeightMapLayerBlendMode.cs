namespace Cosmoteer.Generators.Textures;

/// <summary>
/// Specifies how a heightmap layer should be blended into the previous layer.
/// </summary>
internal enum HeightMapLayerBlendMode
{
	Add,
	Subtract,
	Multiply,
	Replace,
	Min,
	Max
}
