using System;

namespace Halfling.Graphics;

/// <summary>
/// Stores information about a single constant of a shader.
/// </summary>
public abstract class ShaderConstant
{
	/// <summary>
	/// Gets the Shader that contains this constant.
	/// </summary>
	public Shader Shader { get; }

	/// <summary>
	/// Gets the name of this constant.
	/// </summary>
	public string Name { get; }

	/// <summary>
	/// Gets the type of this constant.
	/// </summary>
	public ShaderConstantType Type { get; }

	/// <summary>
	/// Gets the ShaderConstantID for this constant. This ID will be unique across all shaders for all constants of this type.
	/// </summary>
	public ShaderConstantID ID { get; }

	/// <summary>
	/// Gets the System.Type of the value stored by this constant.
	/// </summary>
	public Type SystemType => Type.ToSystemType();

	/// <summary>
	/// Initializes a new ShaderConstant.
	/// </summary>
	protected ShaderConstant(Shader shader, string name, ShaderConstantType type)
	{
		Shader = shader;
		Name = name;
		Type = type;
		ID = ShaderConstantID.Allocate(name, type);
	}
}
