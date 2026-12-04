using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a part statistic.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class PartStatRules
{
	/// <summary>
	/// Specifies a specific built-in stat that can be used as the default value for a part stat.
	/// </summary>
	public enum BuiltinStat
	{
		Cost,
		Size,
		PhysicalSize,
		Density,
		TotalWeight,
		MaxHealth,
		ExplosiveDamageAbsorption,
		InitialPenetrationResistance,
		ContinuingPenetrationResistance,
		CrewCapacity,
		CrewSpeedFactor,
		CrewCongestedSpeedFactor,
		CrewMinimumSpeedFactor,
		CommandPointsProvided,
		CommandPointsUsed
	}

	[Serialize]
	public ID<PartStatRules> ID;

	[Serialize]
	public string FormatKey;

	[Serialize(Optional = true)]
	public BuiltinStat? DefaultBuiltinStat;

	/// <summary>
	/// Returns the default built-in stat values for the specified part.
	/// </summary>
	public bool TryGetDefaultBuiltinStatValues(PartRules part, [MaybeNullWhen(false)] out PartStatValues statValues)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!DefaultBuiltinStat.HasValue)
		{
			statValues = null;
			return false;
		}
		switch (DefaultBuiltinStat.Value)
		{
		case BuiltinStat.Cost:
			statValues = new PartStatValues(part.Cost);
			return true;
		case BuiltinStat.Size:
		{
			Vector2 size = (Vector2)part.Size * part.ShipRules.ShipScale;
			statValues = new PartStatValues(size.X, size.Y);
			return true;
		}
		case BuiltinStat.PhysicalSize:
		{
			Vector2 physicalSize = (Vector2)part.GetPhysicalSize(0) * part.ShipRules.ShipScale;
			statValues = new PartStatValues(physicalSize.X, physicalSize.Y);
			return true;
		}
		case BuiltinStat.Density:
			statValues = new PartStatValues(part.Density);
			return true;
		case BuiltinStat.TotalWeight:
			statValues = new PartStatValues(part.GetTotalWeight());
			return true;
		case BuiltinStat.MaxHealth:
			statValues = new PartStatValues(part.MaxHealth);
			return true;
		case BuiltinStat.ExplosiveDamageAbsorption:
			statValues = new PartStatValues(part.ExplosiveDamageAbsorption.Min.BaseValue * 100f);
			return true;
		case BuiltinStat.InitialPenetrationResistance:
			if (part.InitialPenetrationResistance.Min.BaseValue > 1f)
			{
				statValues = new PartStatValues(part.InitialPenetrationResistance.Min.BaseValue - 1f);
				return true;
			}
			break;
		case BuiltinStat.ContinuingPenetrationResistance:
			if (part.ContinuingPenetrationResistance.Min.BaseValue > 1f)
			{
				statValues = new PartStatValues(part.ContinuingPenetrationResistance.Min.BaseValue - 1f);
				return true;
			}
			break;
		case BuiltinStat.CrewCapacity:
			if (part.CrewCapacity > 0)
			{
				statValues = new PartStatValues(part.CrewCapacity);
				return true;
			}
			break;
		case BuiltinStat.CrewSpeedFactor:
			if (part.CrewSpeedFactor.IsNonZero)
			{
				statValues = new PartStatValues(part.CrewSpeedFactor.Left * 100f, part.CrewSpeedFactor.Right * 100f, part.CrewSpeedFactor.Up * 100f, part.CrewSpeedFactor.Down * 100f);
				return true;
			}
			break;
		case BuiltinStat.CrewCongestedSpeedFactor:
			if (part.CrewCongestedSpeedFactor.IsNonZero)
			{
				statValues = new PartStatValues(part.CrewCongestedSpeedFactor.Left * 100f, part.CrewCongestedSpeedFactor.Right * 100f, part.CrewCongestedSpeedFactor.Up * 100f, part.CrewCongestedSpeedFactor.Down * 100f);
				return true;
			}
			break;
		case BuiltinStat.CrewMinimumSpeedFactor:
			if (part.CrewMinimumSpeedFactor.IsNonZero)
			{
				statValues = new PartStatValues(part.CrewMinimumSpeedFactor.Left * 100f, part.CrewMinimumSpeedFactor.Right * 100f, part.CrewMinimumSpeedFactor.Up * 100f, part.CrewMinimumSpeedFactor.Down * 100f);
				return true;
			}
			break;
		case BuiltinStat.CommandPointsProvided:
			if (part.CommandPointsProvided > 0)
			{
				statValues = new PartStatValues(part.CommandPointsProvided);
				return true;
			}
			break;
		case BuiltinStat.CommandPointsUsed:
			if (part.CommandPointsUsed > 0)
			{
				statValues = new PartStatValues(part.CommandPointsUsed);
				return true;
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		statValues = null;
		return false;
	}
}
