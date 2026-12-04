using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes unsigned 16-bit integer.
/// </summary>
[DefaultSerializer]
public class UInt16Serializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(ushort);
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write((ushort)obj);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write((ushort)obj);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTFieldNode.Replace(node, ((ushort)obj).ToString(CultureInfo.InvariantCulture));
	}

	public bool CanRead(Type type)
	{
		return type == typeof(ushort);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return reader.ReadUInt16();
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return node.GetDataReader().ReadUInt16();
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode f)
		{
			if (ushort.TryParse(f.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
			{
				return value;
			}
			return ExpressionEvaluator.Evaluate<ushort>(f);
		}
		throw new DeserializeException("Cannot read ushort from non-Field node at path " + node.PathAndPosWithFile + ".");
	}
}
