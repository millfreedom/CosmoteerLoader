using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes parts by their ships and locations.
/// </summary>
internal class PartByShipLocSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a PartByShipLocSerializer for the specified game.
	/// </summary>
	public PartByShipLocSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(Part);
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Part part = (Part)obj;
		bool exists = part?.Ship != null;
		dest.Write(exists);
		if (exists)
		{
			part.Ship.UniqueID.WriteTo(dest);
			dest.Write(part.Location);
			dest.Write(part.Rules.ID.ToString());
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(Part);
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source.ReadBoolean())
		{
			ObjectID shipID = ObjectID.ReadFrom(source);
			IntVector2 partLoc = source.ReadIntVector2();
			ID<PartRules> id = new ID<PartRules>(source.ReadString());
			Part part = _game.Sim.Ships[shipID]?.Parts[partLoc];
			if (part != null && part.Rules.ID == id)
			{
				return part;
			}
			return null;
		}
		return null;
	}
}
