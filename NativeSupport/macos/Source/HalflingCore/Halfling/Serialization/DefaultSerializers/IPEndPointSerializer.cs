using System;
using System.Net;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes IPEndPoint objects.
/// </summary>
[DefaultSerializer]
internal class IPEndPointSerializer : IGenericSerializer, IGenericDeserializer
{
	public bool CanWrite(Type type)
	{
		return type == typeof(IPEndPoint);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		IPEndPoint ep = (IPEndPoint)obj;
		writer.WriteToPath("Address", ep.Address, WriteFlags.None, null, member);
		writer.WriteToPath("Port", ep.Port, WriteFlags.None, null, member);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(IPEndPoint);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		IPAddress address = reader.ReadFromPath<IPAddress>("Address", ReadFlags.None, null, member);
		int port = reader.ReadFromPath<int>("Port", ReadFlags.None, null, member);
		return new IPEndPoint(address, port);
	}
}
