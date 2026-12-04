using System.Collections.Generic;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Exposes properties for retrieving Texture and other material property values.
/// </summary>
[DeserializeAs(typeof(Material))]
[ReflectiveSerialization(Explicit = true)]
public interface IMaterial
{
	/// <summary>
	/// Gets the Shader property value.
	/// </summary>
	[Serialize(Optional = true)]
	Shader? Shader { get; }

	/// <summary>
	/// Gets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	[Serialize(Optional = true)]
	ShaderConstantCollection? ShaderConstants { get; }

	/// <summary>
	/// Gets the Texture property value.
	/// </summary>
	[Serialize(Optional = true)]
	Texture? Texture { get; }

	/// <summary>
	/// Gets the Color property value.
	/// </summary>
	[Serialize(Optional = true)]
	Color Color { get; }

	/// <summary>
	/// Gets the TargetBlendMode property value.
	/// </summary>
	[Serialize(Optional = true)]
	TargetBlendMode TargetBlendMode { get; }

	/// <summary>
	/// Returns whether this IMaterial has the same material properties as the specified other IMaterial.
	/// </summary>
	bool EqualsMaterial(IMaterial other)
	{
		if (Shader != other.Shader)
		{
			return false;
		}
		if (Texture != other.Texture)
		{
			return false;
		}
		if (Color != other.Color)
		{
			return false;
		}
		if (TargetBlendMode != other.TargetBlendMode)
		{
			return false;
		}
		if (ShaderConstants != null)
		{
			if (other.ShaderConstants == null)
			{
				return false;
			}
			if (ShaderConstants.Count != other.ShaderConstants.Count)
			{
				return false;
			}
			foreach (var (key, value) in ShaderConstants)
			{
				if (!other.ShaderConstants.TryGetValue(key, out object otherValue) || !object.Equals(value, otherValue))
				{
					return false;
				}
			}
		}
		else if (other.ShaderConstants != null)
		{
			return false;
		}
		return true;
	}
}
