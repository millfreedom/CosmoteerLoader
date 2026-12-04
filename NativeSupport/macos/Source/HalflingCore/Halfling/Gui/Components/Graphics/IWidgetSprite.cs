using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// Exposes properties that should be implemented by all widget sprites.
/// </summary>
public interface IWidgetSprite
{
	/// <summary>
	/// Gets or sets the Shader property value.
	/// </summary>
	Shader? Shader { get; set; }

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	ShaderConstantCollection? ShaderConstants { get; set; }

	/// <summary>
	/// Gets or sets the Texture property value.
	/// </summary>
	Texture? Texture { get; set; }

	/// <summary>
	/// Gets or sets the Color property value.
	/// </summary>
	Color Color { get; set; }

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// </summary>
	TargetBlendMode TargetBlendMode { get; set; }

	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// </summary>
	Color VertexColor { get; set; }

	/// <summary>
	/// Gets or sets the UV coordinates on Texture of the sprite.
	/// </summary>
	Rect UVRect { get; set; }
}
