using System;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Particles;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Deserializes ParticleDataType objects with backwards compatibility.
/// </summary>
[DefaultSerializer(Order = int.MinValue)]
internal class ParticleDataTypeDeserializer : IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanRead(Type type)
	{
		return type == typeof(ParticleDataType);
	}

	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = s.Read<string>(source, ReadFlags.None, null, member);
		return str switch
		{
			"Vector2D" => ParticleDataType.Vector2, 
			"Vector3D" => ParticleDataType.Vector3, 
			"Vector4D" => ParticleDataType.Vector4, 
			"IntVector2D" => ParticleDataType.IntVector2, 
			"IntVector3D" => ParticleDataType.IntVector3, 
			"IntVector4D" => ParticleDataType.IntVector4, 
			_ => Enum.Parse(type, str), 
		};
	}
}
