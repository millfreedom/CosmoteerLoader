using System;
using Cosmoteer.Ships;
using Halfling.Geometry;

namespace Cosmoteer.Simulation.HitEffects;

internal static class PartHitAreaModeExtensions
{
	/// <summary>
	/// Returns the <paramref name="mode" /> appropriate hit area from a set of <paramref name="hitEffectParams" />.
	/// </summary>
	public static IntRect GetHitArea(this PartHitAreaMode mode, HitEffectParams hitEffectParams)
	{
		switch (mode)
		{
		case PartHitAreaMode.None:
			return default;
		case PartHitAreaMode.HitPoint:
		{
			Ship ship = hitEffectParams.HitShip ?? hitEffectParams.HitPart?.Ship;
			if (ship == null)
			{
				return default;
			}
			return IntRect.CenteredOn(GetCell(ship, hitEffectParams.WorldPoint), in IntVector2.One);
		}
		case PartHitAreaMode.PartRect:
			return hitEffectParams.HitPart?.Rect ?? default(IntRect);
		default:
			throw new ArgumentOutOfRangeException("mode", mode, null);
		}
	}

	private static IntVector2 GetCell(Ship ship, Vector2 worldPoint)
	{
		return Ship.GetCellFromShipLoc(ship.DetTransformPointFromWorld(worldPoint));
	}
}
