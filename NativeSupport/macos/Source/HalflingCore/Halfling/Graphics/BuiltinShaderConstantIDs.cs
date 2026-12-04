namespace Halfling.Graphics;

/// <summary>
/// Contains all of shader constant IDs pre-defined by Halfling.
/// </summary>
public static class BuiltinShaderConstantIDs
{
	public static readonly ShaderConstantID Texture = ShaderConstantID.Allocate("_texture", ShaderConstantType.Texture);

	public static readonly ShaderConstantID Color = ShaderConstantID.Allocate("_color", ShaderConstantType.Color);

	public static readonly ShaderConstantID Transform = ShaderConstantID.Allocate("_transform", ShaderConstantType.Matrix);

	public static readonly ShaderConstantID ScreenSize = ShaderConstantID.Allocate("_screenSize", ShaderConstantType.Vector2);

	public static readonly ShaderConstantID Time = ShaderConstantID.Allocate("_time", ShaderConstantType.Float);

	public static readonly ShaderConstantID GameTime = ShaderConstantID.Allocate("_gameTime", ShaderConstantType.Float);

	public static readonly ShaderConstantID InnerRadius = ShaderConstantID.Allocate("_innerRadius", ShaderConstantType.Float);

	public static readonly ShaderConstantID Thickness = ShaderConstantID.Allocate("_thickness", ShaderConstantType.Float);

	public static readonly ShaderConstantID BaseSize = ShaderConstantID.Allocate("_baseSize", ShaderConstantType.Vector2);

	public static readonly ShaderConstantID Mode = ShaderConstantID.Allocate("_mode", ShaderConstantType.Int);
}
