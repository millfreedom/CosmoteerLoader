using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes DateTime objects.
/// </summary>
[DefaultSerializer]
public class DateTimeSerializer : IGenericSerializer, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IGenericDeserializer, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(DateTime);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		DateTime dt = (DateTime)obj;
		writer.WriteToPath("Kind", dt.Kind, WriteFlags.None, null, member);
		writer.WriteToPath("Ticks", dt.Ticks, WriteFlags.None, null, member);
	}

	public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = ((DateTime)obj).ToString("o", CultureInfo.InvariantCulture);
		s.Write(dest, str, WriteFlags.None, null, member);
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		DateTime dt = (DateTime)obj;
		writer.Write((int)dt.Kind);
		writer.Write(dt.Ticks);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		DateTime dt = (DateTime)obj;
		writer.Write((int)dt.Kind);
		writer.Write(dt.Ticks);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(DateTime);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		DateTimeKind kind = reader.ReadFromPath<DateTimeKind>("Kind", ReadFlags.None, null, member);
		long ticks = reader.ReadFromPath<long>("Ticks", ReadFlags.None, null, member);
		return new DateTime(ticks, kind);
	}

	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = s.Read<string>(source, ReadFlags.None, null, member);
		return DateTime.Parse(str, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		DateTimeKind kind = (DateTimeKind)reader.ReadInt32();
		long ticks = reader.ReadInt64();
		return new DateTime(ticks, kind);
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		BinaryReader reader = node.GetDataReader();
		DateTimeKind kind = (DateTimeKind)reader.ReadInt32();
		long ticks = reader.ReadInt64();
		return new DateTime(ticks, kind);
	}
}
