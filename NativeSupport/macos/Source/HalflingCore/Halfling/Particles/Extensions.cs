using System;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Particles;

/// <summary>
/// Contains particle-related extension methods.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Returns the number of bytes stored for each particle for this type of data.
	/// </summary>
	public unsafe static int SizeInBytes(this ParticleDataType type)
	{
		return type switch
		{
			ParticleDataType.Float => 4, 
			ParticleDataType.Angle => sizeof(Angle), 
			ParticleDataType.Vector2 => sizeof(Vector2), 
			ParticleDataType.Vector3 => sizeof(Vector3), 
			ParticleDataType.Vector4 => sizeof(Vector4), 
			ParticleDataType.Color => sizeof(Color), 
			ParticleDataType.Int => 4, 
			ParticleDataType.IntVector2 => sizeof(IntVector2), 
			ParticleDataType.IntVector3 => sizeof(IntVector3), 
			ParticleDataType.IntVector4 => sizeof(IntVector4), 
			_ => throw new ArgumentOutOfRangeException("type", type, null), 
		};
	}
}
