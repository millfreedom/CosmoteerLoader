using System;
using System.IO;
using System.Reflection;
using Cosmoteer.GalaxyMap;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes MapNodes by their unique IDs.
/// </summary>
internal class MapNodeReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a MapNodeReferenceSerializer for the specified game.
	/// </summary>
	public MapNodeReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(MapNode);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		MapNode node = (MapNode)obj;
		bool exists = node != null;
		dest.Write(exists);
		if (exists)
		{
			node.UniqueID.WriteTo(dest);
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(MapNode);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID id = ObjectID.ReadFrom(source);
			return _game.Map.Nodes[id];
		}
		return null;
	}
}
