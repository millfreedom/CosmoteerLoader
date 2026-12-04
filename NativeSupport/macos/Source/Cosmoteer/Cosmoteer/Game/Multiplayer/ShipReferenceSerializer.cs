using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Ships;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes ships by their unique IDs.
/// </summary>
internal class ShipReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a ShipReferenceSerializer for the specified game.
	/// </summary>
	public ShipReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(Ship);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Ship ship = (Ship)obj;
		bool exists = ship != null;
		dest.Write(exists);
		if (exists)
		{
			ship.UniqueID.WriteTo(dest);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Ship);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID id = ObjectID.ReadFrom(source);
			return _game.Sim.Ships[id];
		}
		return null;
	}
}
