using System;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Filters the contained hit effects depending on the shot's target.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TargetFilter")]
[ReflectivePortableHashing(Explicit = true)]
internal class TargetFilterRules : HitEffectRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public readonly EffectFilter? Filter;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowNoTarget;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (ValidateTarget(effectParams))
		{
			HitEffects?.DoEffect(effectParams);
		}
	}

	/// <summary>
	/// Returns whether the targeted part or bullet matches the filter.
	/// </summary>
	private bool ValidateTarget(HitEffectParams effectParams)
	{
		Part targetPart = effectParams.Target as Part;
		Ship targetShip = targetPart?.Ship ?? effectParams.TargetShip;
		if (Filter == null || Filter.ValidateHitShipAndPart(targetShip, targetPart, effectParams.SourceShip, effectParams.SourcePlayerIndex, targetShip, effectParams.Flags, isDetachedPartValid: true))
		{
			return true;
		}
		Bullet targetBullet = effectParams.Target as Bullet;
		if (targetBullet != null && Filter.ValidateHitBullet(targetBullet.Components.Get<BulletTargetable>(), effectParams.SourceShip))
		{
			return true;
		}
		if (AllowNoTarget)
		{
			if (targetPart == null)
			{
				return targetBullet == null;
			}
			return false;
		}
		return false;
	}
}
