using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// Provides information about the capabilities of the underlying graphics hardware.
/// </summary>
public class GraphicsCapabilities(IntVector2 maxTextureSize)
{
	/// <summary>
	/// Gets the maximum size of a single texture.
	/// </summary>
	public IntVector2 MaxTextureSize { get; } = maxTextureSize;
}
