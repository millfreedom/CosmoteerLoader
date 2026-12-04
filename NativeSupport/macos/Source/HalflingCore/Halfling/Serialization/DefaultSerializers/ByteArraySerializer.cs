using System;
using System.IO;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes byte arrays.
/// </summary>
[DefaultSerializer(Order = -1)]
public class ByteArraySerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectBitsSerializer, IBaseSerializer<ObjectBitsSerializer, OBNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectBitsDeserializer, IBaseDeserializer<ObjectBitsSerializer, OBNode>, IObjectBitsContentDeserializer, IBaseContentDeserializer<ObjectBitsSerializer, OBNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(byte[]);
	}

	public void Write(BinarySerializer s, BinaryWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		byte[] bytes = (byte[])obj;
		writer.Write(bytes.Length);
		writer.Write(bytes);
	}

	public void Write(ObjectBitsSerializer s, OBNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		byte[] bytes = (byte[])obj;
		node.Data = (byte[])bytes.Clone();
	}

	public bool CanRead(Type type)
	{
		return type == typeof(byte[]);
	}

	public object? Read(BinarySerializer s, BinaryReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int length = reader.ReadInt32();
		return reader.ReadBytes(length);
	}

	public object? Read(ObjectBitsSerializer s, OBNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return (byte[])node.Data.Clone();
	}

	public bool CanReadContent(Type type)
	{
		return type == typeof(byte[]);
	}

	public void ReadContent(ObjectBitsSerializer s, OBNode node, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		byte[] bytes = (byte[])obj;
		if (bytes.Length != node.Data.Length)
		{
			throw new DeserializeException($"Expected to OBNode to have {bytes.Length} bytes but it actually has {node.Data.Length} bytes.");
		}
		Array.Copy(node.Data, bytes, bytes.Length);
	}
}
