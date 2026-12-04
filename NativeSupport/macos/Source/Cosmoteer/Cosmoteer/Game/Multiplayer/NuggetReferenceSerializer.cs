using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Resources;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes resource nuggets by their unique IDs.
/// </summary>
internal class NuggetReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a NuggetReferenceSerializer for the specified game.
	/// </summary>
	public NuggetReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(Nugget);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Nugget nugget = (Nugget)obj;
		bool exists = nugget != null;
		dest.Write(exists);
		if (exists)
		{
			nugget.UniqueID.WriteTo(dest);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Nugget);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID id = ObjectID.ReadFrom(source);
			return _game.Sim.Nuggets[id];
		}
		return null;
	}
}
