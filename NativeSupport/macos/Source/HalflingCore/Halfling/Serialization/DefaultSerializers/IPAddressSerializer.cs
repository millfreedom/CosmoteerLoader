using System;
using System.IO;
using System.Net;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserialzies IPAddress objects.
/// </summary>
[DefaultSerializer]
internal class IPAddressSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(IPAddress);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		IPAddress ip = (IPAddress)obj;
		s.Write(dest, ip.GetAddressBytes(), WriteFlags.None, null, member);
	}

	public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		IPAddress ip = (IPAddress)obj;
		s.Write(dest, ip.ToString(), WriteFlags.None, null, member);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(IPAddress);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		byte[] bytes = s.Read<byte[]>(source, ReadFlags.None, null, member);
		return new IPAddress(bytes);
	}

	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string str = s.Read<string>(source, ReadFlags.None, null, member);
		return IPAddress.Parse(str);
	}
}
