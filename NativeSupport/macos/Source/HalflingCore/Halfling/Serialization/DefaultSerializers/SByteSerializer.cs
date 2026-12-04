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
/// Serializes and deserializes signed bytes.
/// </summary>
[DefaultSerializer]
public class SByteSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(sbyte);
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write((sbyte)obj);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write((sbyte)obj);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTFieldNode.Replace(node, ((sbyte)obj).ToString(CultureInfo.InvariantCulture));
	}

	public bool CanRead(Type type)
	{
		return type == typeof(sbyte);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return reader.ReadSByte();
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return node.GetDataReader().ReadSByte();
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode f)
		{
			if (sbyte.TryParse(f.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
			{
				return value;
			}
			return ExpressionEvaluator.Evaluate<sbyte>(f);
		}
		throw new DeserializeException("Cannot read sbyte from non-Field node at path " + node.PathAndPosWithFile + ".");
	}
}
