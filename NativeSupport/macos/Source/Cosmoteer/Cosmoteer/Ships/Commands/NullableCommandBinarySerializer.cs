using System;
using System.IO;
using System.Reflection;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Allows null commands to be serialized and deserialized.
/// </summary>
internal class NullableCommandBinarySerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(Command);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		dest.Write(obj != null);
		if (obj != null)
		{
			s.Write(dest, obj, type, WriteFlags.SkipCustomSerializer);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Command);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			return s.Read(source, type, ReadFlags.SkipCustomDeserializer);
		}
		return null;
	}
}
