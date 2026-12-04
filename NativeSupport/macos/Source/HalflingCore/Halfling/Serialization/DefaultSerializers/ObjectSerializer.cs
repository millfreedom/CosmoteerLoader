using System;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes objects of type 'object' by also serializing and deserializing their type.
/// </summary>
[DefaultSerializer]
public class ObjectSerializer : IGenericSerializer, IGenericDeserializer
{
	private static class NullType
	{
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(object);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (obj != null)
		{
			writer.WriteToPath("Type", obj.GetType(), WriteFlags.None, null, member);
			writer.WriteToPath("Value", obj, WriteFlags.None, progressTracker, member);
		}
		else
		{
			writer.WriteToPath("Type", typeof(NullType), WriteFlags.None, null, member);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(object);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type objType = reader.ReadFromPath<Type>("Type", ReadFlags.None, null, member);
		if (!(objType == typeof(NullType)))
		{
			return reader.ReadFromPath("Value", objType, ReadFlags.None, progressTracker, member);
		}
		return null;
	}
}
