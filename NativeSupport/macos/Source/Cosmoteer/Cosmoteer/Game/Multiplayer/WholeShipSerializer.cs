using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Ships;
using Halfling;
using Halfling.ObjectBits;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes whole ship objects.
/// </summary>
internal class WholeShipSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(Ship);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OBNode root = new OBNode();
		App.ObjectBitsSerializer.Write(root, obj, typeof(Ship));
		root.WriteTo(dest);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Ship);
	}

	public object Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		OBNode root = new OBNode(source);
		return App.ObjectBitsSerializer.Read<Ship>(root);
	}
}
