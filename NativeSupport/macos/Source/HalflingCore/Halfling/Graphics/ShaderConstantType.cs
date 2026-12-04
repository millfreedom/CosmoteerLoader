namespace Halfling.Graphics;

/// <summary>
/// Enumerates the available types of constants that can be supplied to a shader.
/// </summary>
public enum ShaderConstantType : byte
{
	Bool,
	Int,
	Float,
	Vector2,
	Vector3,
	Vector4,
	Color,
	Matrix,
	Texture
}
