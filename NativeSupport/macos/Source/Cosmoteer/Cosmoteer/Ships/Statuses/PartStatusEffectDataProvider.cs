using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses;

internal class PartStatusEffectDataProvider : IStatusEffectDataProvider<Part>
{
	public bool TryGetLocationAtCell(IntVector2 cellLocation, Ship ship, [NotNullWhen(true)] out Part? location)
	{
		location = ship.Parts[cellLocation];
		return location != null;
	}

	public IntRect GetLocalRect(Part location, Ship ship)
	{
		return location.Rect;
	}

	public Vector2 GetLocalCenter(Part location, Ship ship)
	{
		return location.LocalCenter;
	}

	public Direction GetLocalDirection(Part location, Ship ship)
	{
		return location.Direction;
	}

	public Vector2 GetWorldCenter(Status<Part> status, Ship ship)
	{
		return status.Location.WorldCenter;
	}

	public Vector2 GetDetWorldCenter(Status<Part> status, Ship ship)
	{
		return status.Location.DetWorldCenter;
	}

	public Direction GetWorldDirection(Status<Part> status, Ship ship)
	{
		return status.Location.WorldDirection;
	}

	public Direction GetDetWorldDirection(Status<Part> status, Ship ship)
	{
		return ship.DetTransformRotationToWorld(status.Location.Direction);
	}

	public IReadOnlyDictionary<BuffType, float>? GetBuffs(Status<Part> status, Ship ship)
	{
		return status.Location.Buffs;
	}

	public void PopulateStatuses(Status<Part> status, Ship ship, Dictionary<StatusType, StatusLocationValueSource> statusDict)
	{
		if (status.Location.Statuses == null)
		{
			return;
		}
		foreach (var (type, info) in status.Location.Statuses)
		{
			if (info.IsValueValid)
			{
				statusDict.Add(type, new StatusLocationValueSource(info));
			}
		}
	}

	public void PopulateStatuses(Status<Part> status, Ship ship, Dictionary<StatusType, IStatusLocationInfo> statusDict)
	{
		if (status.Location.Statuses == null)
		{
			return;
		}
		foreach (var (type, info) in status.Location.Statuses)
		{
			if (info.IsValueValid)
			{
				statusDict.Add(type, info);
			}
		}
	}

	public Part GetHitPart(Status<Part> status, Ship ship)
	{
		return status.Location;
	}

	public Part GetPartAtLocation(Part location, Ship ship)
	{
		return location;
	}
}
