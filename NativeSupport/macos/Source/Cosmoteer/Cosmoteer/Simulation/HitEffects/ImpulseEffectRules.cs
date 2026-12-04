using System;
using Cosmoteer.Bullets;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies an instant physics impulse to a hit ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Impulse")]
[ReflectivePortableHashing(Explicit = true)]
internal class ImpulseEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ModifiableFloat Impulse;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ApplyToCenterOfMass;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseEffectDirection;

	[Serialize(Optional = true)]
	[PortableHash]
	public readonly EffectFilter? Filter;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		Vector2 worldNormal = (UseEffectDirection ? effectParams.WorldVelocity.Normalize() : Vector2.FromAngle(effectParams.WorldDirection));
		if (effectParams.HitShield != null)
		{
			if (Filter == null || Filter.ValidateHitShield(effectParams.HitShield, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
			{
				PushShip(effectParams.HitShip, effectParams, worldNormal);
			}
		}
		else if (effectParams.HitPart != null)
		{
			if (Filter == null || Filter.ValidateHitShipAndPart(effectParams.HitShip, effectParams.HitPart, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, isDetachedPartValid: true))
			{
				PushShip(effectParams.HitShip, effectParams, worldNormal);
			}
		}
		else if (effectParams.HitBullet != null)
		{
			if (Filter == null || Filter.ValidateHitBullet(effectParams.HitBullet, effectParams.SourceShip))
			{
				PushBullet(effectParams.HitBullet.Bullet, effectParams, worldNormal);
			}
		}
		else if (effectParams.HitCrew != null && (Filter == null || Filter.ValidateHitCrew(effectParams.HitCrew, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip)))
		{
			PushCrew(effectParams.HitCrew, effectParams, worldNormal);
		}
	}

	/// <summary>
	/// Pushes the specified ship.
	/// </summary>
	private void PushShip(Ship pushedShip, HitEffectParams effectParams, Vector2 worldNormal)
	{
		if (!pushedShip.ExistsInSim(effectParams.Sim))
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (ApplyToCenterOfMass)
			{
				pushedShip.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams));
			}
			else
			{
				pushedShip.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams), effectParams.WorldPoint);
			}
		}
	}

	/// <summary>
	/// Pushes the specified bullet.
	/// </summary>
	private void PushBullet(Bullet pushedBullet, HitEffectParams effectParams, Vector2 worldNormal)
	{
		if (pushedBullet.IsMarkedForDestruction || pushedBullet.Sim != effectParams.Sim)
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (ApplyToCenterOfMass)
			{
				pushedBullet.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams));
			}
			else
			{
				pushedBullet.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams), effectParams.WorldPoint);
			}
		}
	}

	/// <summary>
	/// Pushes the specified crew.
	/// </summary>
	private void PushCrew(SpaceCrew pushedCrew, HitEffectParams effectParams, Vector2 worldNormal)
	{
		if (pushedCrew.Sim != effectParams.Sim)
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (ApplyToCenterOfMass)
			{
				pushedCrew.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams));
			}
			else
			{
				pushedCrew.Physics.Body.ApplyLinearImpulse(worldNormal * Impulse.GetValue(effectParams), effectParams.WorldPoint);
			}
		}
	}
}
