using System.Collections.Generic;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses;

internal class TileStatusEffectDataProvider : IStatusEffectDataProvider<IntVector2>
{
	public bool TryGetLocationAtCell(IntVector2 cellLocation, Ship ship, out IntVector2 location)
	{
		location = cellLocation;
		return true;
	}

	public IntRect GetLocalRect(IntVector2 location, Ship ship)
	{
		return new IntRect(in location, in IntVector2.One);
	}

	public Vector2 GetLocalCenter(IntVector2 location, Ship ship)
	{
		return (Vector2)location + Vector2.Half;
	}

	public Direction GetLocalDirection(IntVector2 location, Ship ship)
	{
		return Direction.Up;
	}

	public Vector2 GetWorldCenter(Status<IntVector2> status, Ship ship)
	{
		return ship.TransformPointToWorld((Vector2)status.Location + Vector2.Half);
	}

	public Vector2 GetDetWorldCenter(Status<IntVector2> status, Ship ship)
	{
		return ship.DetTransformPointToWorld((Vector2)status.Location + Vector2.Half);
	}

	public Direction GetWorldDirection(Status<IntVector2> status, Ship ship)
	{
		return ship.WorldFlightDirection;
	}

	public Direction GetDetWorldDirection(Status<IntVector2> status, Ship ship)
	{
		return ship.DetWorldFlightDirection;
	}

	public IReadOnlyDictionary<BuffType, float>? GetBuffs(Status<IntVector2> status, Ship ship)
	{
		return ship.Parts[status.Location]?.Buffs;
	}

	public void PopulateStatuses(Status<IntVector2> status, Ship ship, Dictionary<StatusType, StatusLocationValueSource> statusDict)
	{
		foreach (TileStatusHandler handler in ship.Statuses.TileHandlers)
		{
			if (handler.TryGetActiveLocationInfo(status.Location, out IStatusLocationInfo info))
			{
				statusDict.Add(handler.StatusType, new StatusLocationValueSource(info));
			}
		}
		_AddPartLayerStatuses();
		void _AddPartLayerStatuses()
		{
			Part part = ship.Parts[status.Location];
			if (part == null || part.Statuses == null)
			{
				return;
			}
			foreach (var (statusType2, info2) in part.Statuses)
			{
				if (statusType2.Layer != StatusLayer.Tile && info2.IsValueValid)
				{
					statusDict.Add(statusType2, new StatusLocationValueSource(info2));
				}
			}
		}
	}

	public void PopulateStatuses(Status<IntVector2> status, Ship ship, Dictionary<StatusType, IStatusLocationInfo> statusDict)
	{
		foreach (TileStatusHandler handler in ship.Statuses.TileHandlers)
		{
			if (handler.TryGetActiveLocationInfo(status.Location, out IStatusLocationInfo info))
			{
				statusDict.Add(handler.StatusType, info);
			}
		}
		_AddPartLayerStatuses();
		void _AddPartLayerStatuses()
		{
			Part part = ship.Parts[status.Location];
			if (part == null || part.Statuses == null)
			{
				return;
			}
			foreach (var (statusType2, info2) in part.Statuses)
			{
				if (statusType2.Layer != StatusLayer.Tile && info2.IsValueValid)
				{
					statusDict.Add(statusType2, info2);
				}
			}
		}
	}

	public Part? GetHitPart(Status<IntVector2> status, Ship ship)
	{
		return ship.Parts[status.Location];
	}

	public Part? GetPartAtLocation(IntVector2 location, Ship ship)
	{
		return ship.Parts[location];
	}
}
