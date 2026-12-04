using System;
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
/// Serializes and deserializes booleans.
/// </summary>
[DefaultSerializer]
public class BooleanSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(bool);
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write((bool)obj);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write((bool)obj);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OTFieldNode.Replace(node, ((bool)obj) ? "true" : "false");
	}

	public bool CanRead(Type type)
	{
		return type == typeof(bool);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return reader.ReadBoolean();
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return node.GetDataReader().ReadBoolean();
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode f)
		{
			return Parse(f.Value);
		}
		throw new DeserializeException("Cannot read bool from non-Field node at path " + node.PathAndPosWithFile + ".");
	}

	private static bool Parse(string str)
	{
		if (str.Equals("true", StringComparison.OrdinalIgnoreCase) || str.Equals("yes", StringComparison.OrdinalIgnoreCase) || str.Equals("1", StringComparison.Ordinal) || str.Equals("y", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (str.Equals("false", StringComparison.OrdinalIgnoreCase) || str.Equals("no", StringComparison.OrdinalIgnoreCase) || str.Equals("0", StringComparison.Ordinal) || str.Equals("n", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		throw new DeserializeException("Unable to parse boolean from string \"" + str + "\".");
	}
}
