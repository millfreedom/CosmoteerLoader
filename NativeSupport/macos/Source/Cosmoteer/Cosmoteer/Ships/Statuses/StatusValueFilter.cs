using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class StatusValueFilter
{
	[PortableHash]
	public StatusType StatusType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinValue = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxValue = float.PositiveInfinity;

	[GenericConstructor]
	protected StatusValueFilter(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		ID<StatusType> statusTypeID = reader.ReadFromPath<ID<StatusType>>("StatusType");
		StatusType = null;
		Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeID, (StatusType statusType) =>
		{
			StatusType = statusType;
		});
	}

	public bool IsMatch(float value)
	{
		if (MinValue <= value)
		{
			return value <= MaxValue;
		}
		return false;
	}

	public bool IsMatch(Part part)
	{
		if (part.Statuses == null || !part.Statuses.TryGetValue(StatusType, out IStatusLocationInfo statusInfo) || !statusInfo.IsValueValid)
		{
			return false;
		}
		return IsMatch(statusInfo.CombinedValue);
	}

	public bool IsMatch(Ship ship, IntVector2 cell)
	{
		if (StatusType.Layer == StatusLayer.Part)
		{
			Part p = ship.Parts[cell];
			if (p != null)
			{
				return IsMatch(p);
			}
			return false;
		}
		if (ship.Statuses.TryGetLocationInfo(StatusType, cell, out IStatusLocationInfo locationInfo))
		{
			return IsMatch(locationInfo.CombinedValue);
		}
		return false;
	}

	public bool IsMatch<T>(IReadOnlyDictionary<StatusType, T>? statusValues) where T : IConditionalValueSource<float>
	{
		if (statusValues != null && statusValues.TryGetValue(StatusType, out T valueSource) && valueSource.IsValueValid)
		{
			return IsMatch(valueSource.Value);
		}
		return false;
	}
}
