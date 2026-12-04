using System;
using System.IO;
using System.Reflection;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Serializes and deserializes the various queued construction/deconstruction objects.
/// </summary>
internal class QueuedConstructionReferenceSerializer : IBinarySerializer, IBaseSerializer<BinarySerializer, BinaryWriter>, IBinaryDeserializer, IBaseDeserializer<BinarySerializer, BinaryReader>
{
	private enum QueuedConstructionType
	{
		QueuedPartConstruction,
		QueuedPartDeconstruction,
		QueuedDoorConstruction,
		QueuedDoorDeconstruction,
		QueuedPartRepair
	}

	private readonly GameRoot _game;

	/// <summary>
	/// Creates a QueuedConstructionReferenceSerializer for the specified game.
	/// </summary>
	public QueuedConstructionReferenceSerializer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool CanWrite(Type type)
	{
		if (!(type == typeof(QueuedPartConstruction)) && !(type == typeof(QueuedPartDeconstruction)) && !(type == typeof(QueuedDoorConstruction)) && !(type == typeof(QueuedDoorDeconstruction)))
		{
			return type == typeof(QueuedPartRepair);
		}
		return true;
	}

	public void Write(BinarySerializer s, BinaryWriter dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (obj == null)
		{
			dest.Write(value: false);
			return;
		}
		dest.Write(value: true);
		SimpleShipComponent ssc = (SimpleShipComponent)obj;
		ssc.Ship.UniqueID.WriteTo(dest);
		if (!(obj is QueuedPartConstruction qpc))
		{
			if (!(obj is QueuedPartDeconstruction qpd))
			{
				if (!(obj is QueuedDoorConstruction qdc))
				{
					if (!(obj is QueuedDoorDeconstruction qdd))
					{
						if (!(obj is QueuedPartRepair qpr))
						{
							throw new NotSupportedException();
						}
						s.Write(dest, QueuedConstructionType.QueuedPartRepair);
						s.Write(dest, (PartInfo)qpr.Part);
					}
					else
					{
						s.Write(dest, QueuedConstructionType.QueuedDoorDeconstruction);
						s.Write(dest, (DoorInfo)qdd.Door);
					}
				}
				else
				{
					s.Write(dest, QueuedConstructionType.QueuedDoorConstruction);
					s.Write(dest, qdc.Door);
				}
			}
			else
			{
				s.Write(dest, QueuedConstructionType.QueuedPartDeconstruction);
				s.Write(dest, (PartInfo)qpd.Part);
			}
		}
		else
		{
			s.Write(dest, QueuedConstructionType.QueuedPartConstruction);
			s.Write(dest, qpc.Part);
		}
	}

	public bool CanRead(Type type)
	{
		if (!(type == typeof(QueuedPartConstruction)) && !(type == typeof(QueuedPartDeconstruction)) && !(type == typeof(QueuedDoorConstruction)) && !(type == typeof(QueuedDoorDeconstruction)))
		{
			return type == typeof(QueuedPartRepair);
		}
		return true;
	}

	public object? Read(BinarySerializer s, BinaryReader source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!source.ReadBoolean())
		{
			return null;
		}
		ObjectID shipID = ObjectID.ReadFrom(source);
		Ship ship = _game.Sim.Ships[shipID];
		switch (s.Read<QueuedConstructionType>(source))
		{
		case QueuedConstructionType.QueuedPartConstruction:
		{
			PartInfo pi3 = s.Read<PartInfo>(source);
			return ship?.ConstructionManager.GetQueuedConstruction(pi3);
		}
		case QueuedConstructionType.QueuedPartDeconstruction:
		{
			PartInfo pi2 = s.Read<PartInfo>(source);
			Part p2 = ship?.Parts.GetExactPart(pi2);
			if (p2 != null)
			{
				return ship.ConstructionManager.GetQueuedDeconstruction(p2);
			}
			return null;
		}
		case QueuedConstructionType.QueuedDoorConstruction:
		{
			DoorInfo di2 = s.Read<DoorInfo>(source);
			return ship?.ConstructionManager.GetQueuedConstruction(di2);
		}
		case QueuedConstructionType.QueuedDoorDeconstruction:
		{
			DoorInfo di = s.Read<DoorInfo>(source);
			return ship?.ConstructionManager.GetQueuedDeconstruction(di);
		}
		case QueuedConstructionType.QueuedPartRepair:
		{
			PartInfo pi = s.Read<PartInfo>(source);
			Part p = ship?.Parts.GetExactPart(pi);
			if (p != null)
			{
				return ship.ConstructionManager.GetQueuedRepair(p);
			}
			return null;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}
}
