using System;
using System.Globalization;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes TimeSpan objects.
/// </summary>
[DefaultSerializer]
public class TimeSpanSerializer : IGenericSerializer, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IGenericDeserializer, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(TimeSpan);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(((TimeSpan)obj).Ticks, WriteFlags.None, null, member);
	}

	public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = ((TimeSpan)obj).ToString("c", CultureInfo.InvariantCulture);
		s.Write(dest, str, WriteFlags.None, null, member);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(TimeSpan);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return new TimeSpan(reader.Read<long>(ReadFlags.None, null, member));
	}

	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = s.Read<string>(source, ReadFlags.None, null, member);
		return TimeSpan.Parse(str, CultureInfo.InvariantCulture);
	}
}
