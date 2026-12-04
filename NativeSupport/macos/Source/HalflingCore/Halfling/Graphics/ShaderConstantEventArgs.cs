using System;

namespace Halfling.Graphics;

/// <summary>
/// Stores data for an event related to a shader constant.
/// </summary>
public class ShaderConstantEventArgs : EventArgs
{
	/// <summary>
	/// Gets the ID of the shader constant.
	/// </summary>
	public ShaderConstantID ID { get; }

	/// <summary>
	/// Gets the type of the constant.
	/// </summary>
	public ShaderConstantType Type { get; }

	/// <summary>
	/// Creates a new ShaderConstantEventArgs.
	/// </summary>
	public ShaderConstantEventArgs(ShaderConstantID id, ShaderConstantType type)
	{
		ID = id;
		Type = type;
	}
}
