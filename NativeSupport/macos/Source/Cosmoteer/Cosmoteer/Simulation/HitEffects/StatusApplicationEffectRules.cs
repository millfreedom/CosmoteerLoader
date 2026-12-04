using System.ComponentModel;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies a status to a single hit object.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusApplication")]
internal class StatusApplicationEffectRules : BaseStatusApplicationEffectRules
{
	/// <summary>
	/// Whether the effect should apply to each tile of the hit part, or just the tile matching the hit location.
	/// Only applicable to tile-layer statuses.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ApplyToAllHitPartTiles;

	/// <summary>
	/// Whether the status value will be divided by the tile-area of the hit part.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DivideValueByPartArea;

	/// <summary>
	/// Whether the status value will be divided by the max health of the hit part.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DivideValueByPartHealth;

	/// <summary>
	/// Whether the status value will be divided by the part's current health percentage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DivideValueByPartHealthFactor;

	[GenericConstructor]
	protected StatusApplicationEffectRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	public override void DoEffect(HitEffectParams effectParams)
	{
		switch (StatusType.Layer)
		{
		case StatusLayer.Part:
			ApplyToPart(effectParams);
			break;
		case StatusLayer.Tile:
			ApplyToTile(effectParams);
			break;
		default:
			throw new InvalidEnumArgumentException("Unhandled StatusLayer value");
		}
	}

	private void ApplyToTile(HitEffectParams effectParams)
	{
		Ship ship = effectParams.HitPart?.Ship;
		if (ship == null || (!ApplyToAllHitPartTiles && !TestChanceToApply(effectParams)) || !ValidateFilter(effectParams))
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (ApplyToAllHitPartTiles)
			{
				_ApplyToTilesOnPart();
			}
			else
			{
				_ApplyToSingleTile();
			}
		}
		void _ApplyToSingleTile()
		{
			Vector2 localPoint = ship.DetTransformPointFromWorld(effectParams.WorldPoint);
			IntVector2 cell = effectParams.HitPart.PhysicalRect.ClampPoint(Ship.GetCellFromShipLoc(localPoint));
			Time duration = GetDuration(effectParams);
			Time? initialDuration = InitialStatusDuration?.GetValue(effectParams);
			float value = GetValue(effectParams);
			float maxValue = GetMaxValue(effectParams);
			ship.Statuses.ApplyStatus(StatusType, cell, duration, value, effectParams.SourceShip, effectParams.SourcePart, effectParams.SourcePlayerIndex, effectParams.HitCollider, ignoreResistances: false, initialDuration, maxValue);
		}
		void _ApplyToTilesOnPart()
		{
			foreach (IntVector2 cell in effectParams.HitPart.PhysicalRect)
			{
				float value = GetValue(effectParams);
				float maxValue = GetMaxValue(effectParams);
				float duration = GetDuration(effectParams);
				float? num = InitialStatusDuration?.GetValue(effectParams);
				ship.Statuses.ApplyStatus(StatusType, cell, duration, value, effectParams.SourceShip, effectParams.SourcePart, effectParams.SourcePlayerIndex, effectParams.HitCollider, ignoreResistances: false, num, maxValue);
			}
		}
	}

	private void ApplyToPart(HitEffectParams effectParams)
	{
		Ship ship = effectParams.HitPart?.Ship;
		if (ship == null || !TestChanceToApply(effectParams) || !ValidateFilter(effectParams))
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			Time duration = GetDuration(effectParams);
			Time? initialDuration = InitialStatusDuration?.GetValue(effectParams);
			float value = GetValue(effectParams);
			float maxValue = GetMaxValue(effectParams);
			ship.Statuses.ApplyStatus(StatusType, effectParams.HitPart, duration, value, effectParams.SourceShip, effectParams.SourcePart, effectParams.SourcePlayerIndex, effectParams.HitCollider, ignoreResistances: false, initialDuration, maxValue);
		}
	}

	private bool TestChanceToApply(HitEffectParams effectParams)
	{
		float chance = StatusChance.GetValue(effectParams);
		if (!(chance >= 1f))
		{
			if (chance <= 0f)
			{
				return false;
			}
			return effectParams.Sim.Rand.Single() < chance;
		}
		return true;
	}

	private bool ValidateFilter(HitEffectParams ep)
	{
		if (ep.HitShield == null)
		{
			return Filter.ValidateHitShipAndPart(ep.HitShip, ep.HitPart, ep.SourceShip, ep.SourcePlayerIndex, ep.TargetShip, ep.Flags);
		}
		return Filter.ValidateHitShield(ep.HitShield, ep.SourceShip, ep.SourcePlayerIndex, ep.TargetShip);
	}

	private new float GetValue(HitEffectParams effectParams)
	{
		float value = base.GetValue(effectParams);
		if (DivideValueByPartArea)
		{
			value /= (float)effectParams.HitPart.PhysicalRect.Area;
		}
		if (DivideValueByPartHealth)
		{
			value /= (float)effectParams.HitPart.Rules.MaxHealth;
		}
		if (DivideValueByPartHealthFactor)
		{
			value /= 1f - effectParams.HitPart.DamageFraction;
		}
		return value;
	}
}
