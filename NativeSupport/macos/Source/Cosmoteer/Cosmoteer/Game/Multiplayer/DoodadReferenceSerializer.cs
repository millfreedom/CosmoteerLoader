using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Simulation.Doodads;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes doodads by their unique IDs.
/// </summary>
internal class DoodadReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a DoodadReferenceSerializer for the specified game.
	/// </summary>
	public DoodadReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(Doodad);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Doodad doodad = (Doodad)obj;
		bool exists = doodad != null;
		dest.Write(exists);
		if (exists)
		{
			doodad.UniqueID.WriteTo(dest);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Doodad);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID id = ObjectID.ReadFrom(source);
			return _game.Sim.Doodads[id];
		}
		return null;
	}
}
