using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserialized part components using their parts and IDs.
/// </summary>
internal class PartComponentByIDSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	public bool CanWrite(Type type)
	{
		return typeof(PartComponent).IsAssignableFrom(type);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		PartComponent pc = (PartComponent)obj;
		bool exists = pc?.Ship != null;
		dest.Write(exists);
		if (exists)
		{
			s.Write(dest, pc.Part);
			dest.Write(pc.Rules.ID.ToString());
		}
	}

	public bool CanRead(Type type)
	{
		return typeof(PartComponent).IsAssignableFrom(type);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			Part part = s.Read<Part>(source);
			string id = source.ReadString();
			PartComponent component = null;
			part?.TryGetComponent<PartComponent>(new ID<PartComponentRules>(id), out component);
			return component;
		}
		return null;
	}
}
