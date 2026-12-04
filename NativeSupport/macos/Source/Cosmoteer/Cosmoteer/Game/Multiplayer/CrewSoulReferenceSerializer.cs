using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Crew;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes CrewSoul objects by their unique IDs.
/// </summary>
internal class CrewSoulReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a new CrewSoulReferenceSerializer for the specified game.
	/// </summary>
	public CrewSoulReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(CrewSoul);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		CrewSoul c = (CrewSoul)obj;
		bool exists = c != null;
		dest.Write(exists);
		if (exists)
		{
			c.UniqueID.WriteTo(dest);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(CrewSoul);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID id = ObjectID.ReadFrom(source);
			return _game.Sim.Crew[id];
		}
		return null;
	}
}
