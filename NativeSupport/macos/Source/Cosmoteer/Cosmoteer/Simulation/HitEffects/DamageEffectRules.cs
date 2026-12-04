using System;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Hits;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies damage to a single hit object.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Damage")]
[ReflectivePortableHashing(Explicit = true)]
internal class DamageEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ModifiableInt Damage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DamagePerTileHealth = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletComponentRules>? DamagePool;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DamagePoolFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt? MaxDamageFromPool;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DoPooledDamageFirst;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<DamageType> DamageType = Cosmoteer.DamageType.Default;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SpawnUnderlying = true;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TreatShieldAsPart;

	/// <summary>
	/// The mode of calculating the 'direct hit area' of this effect.
	/// Used to determine reactions to the hit.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public PartHitAreaMode HitAreaMode = PartHitAreaMode.HitPoint;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (Filter.ValidateHitShield(effectParams.HitShield, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
			{
				HitShield(effectParams.HitShield, effectParams);
			}
			if (Filter.ValidateHitShipAndPart(effectParams.HitShip, effectParams.HitPart, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags))
			{
				HitPart(effectParams.HitPart, effectParams.HitCollider, effectParams.HitShield, effectParams);
			}
			if (Filter.ValidateHitBullet(effectParams.HitBullet, effectParams.SourceShip))
			{
				HitBullet(effectParams.HitBullet, effectParams);
			}
			if (Filter.ValidateHitCrew(effectParams.HitCrew, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
			{
				HitCrew(effectParams.HitCrew, effectParams);
			}
		}
	}

	/// <summary>
	/// Damages the hit part, if any.
	/// </summary>
	private void HitPart(Part hitPart, BaseCollider? hitCollider, ArcShield? hitShield, HitEffectParams effectParams)
	{
		float damageFactor;
		bool spawnUnderlying;
		IntRect hitArea;
		if (TreatShieldAsPart || hitShield == null)
		{
			damageFactor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, hitPart.Ship);
			spawnUnderlying = SpawnUnderlying && (effectParams.Flags & HitEffectFlags.DontSpawnUnderlying) == 0;
			hitArea = HitAreaMode.GetHitArea(effectParams);
			if (DoPooledDamageFirst)
			{
				_DoPooledDamage();
				_DoBaseDamage();
			}
			else
			{
				_DoBaseDamage();
				_DoPooledDamage();
			}
		}
		void _DoBaseDamage()
		{
			if (hitPart.Health > 0)
			{
				float scaledDamagePerTileHealth = DamagePerTileHealth.GetValue(effectParams) * hitPart.Rules.HealthPerTile * damageFactor;
				int dmg = (int)((float)Damage.GetValue(effectParams) * damageFactor + scaledDamagePerTileHealth);
				hitPart.OnHit(dmg, DamageType, hitCollider, spawnUnderlying, hitArea);
			}
		}
		void _DoPooledDamage()
		{
			if (DamagePool.HasValue && hitPart.Health > 0)
			{
				BulletDamagePool damagePool = (BulletDamagePool)effectParams.SourceBullet.ComponentsByID[DamagePool.Value];
				float factor = DamagePoolFactor.GetValue(effectParams) * damageFactor;
				if (damagePool.DamageRemaining > 0)
				{
					int maxDamage = (int)((float)damagePool.DamageRemaining * factor);
					int? num = MaxDamageFromPool?.GetValue(effectParams);
					if (num.HasValue)
					{
						int maxDamageFromPool = num.GetValueOrDefault();
						maxDamage = Mathx.Min(maxDamage, maxDamageFromPool);
					}
					int usedDamage = hitPart.OnHit(maxDamage, DamageType, hitCollider, spawnUnderlying, hitArea);
					damagePool.DamageRemaining -= (int)Mathx.Ceiling((float)usedDamage / factor);
				}
			}
		}
	}

	/// <summary>
	/// Damages the hit shield, if any.
	/// </summary>
	private void HitShield(ArcShield hitShield, HitEffectParams effectParams)
	{
		float damageFactor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, hitShield.Ship);
		if (DoPooledDamageFirst)
		{
			_DoPooledDamage();
			_DoBaseDamage();
		}
		else
		{
			_DoBaseDamage();
			_DoPooledDamage();
		}
		void _DoBaseDamage()
		{
			if (hitShield.IsOperational)
			{
				hitShield.OnHit(effectParams.WorldPoint, (int)((float)Damage.GetValue(effectParams) * damageFactor), DamageType);
			}
		}
		void _DoPooledDamage()
		{
			if (DamagePool.HasValue && hitShield.EffectiveHealth > 0)
			{
				BulletDamagePool damagePool = (BulletDamagePool)effectParams.SourceBullet.ComponentsByID[DamagePool.Value];
				if (damagePool.DamageRemaining > 0)
				{
					int pooledDamage = Mathx.Min(hitShield.EffectiveHealth, damagePool.DamageRemaining);
					hitShield.OnHit(effectParams.WorldPoint, pooledDamage, DamageType);
					damagePool.DamageRemaining -= pooledDamage;
				}
			}
		}
	}

	/// <summary>
	/// Damages the hit bullet, if any.
	/// </summary>
	private void HitBullet(BulletTargetable hitBullet, HitEffectParams effectParams)
	{
		float damageFactor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, hitBullet);
		if (DoPooledDamageFirst)
		{
			_DoPooledDamage();
			_DoBaseDamage();
		}
		else
		{
			_DoBaseDamage();
			_DoPooledDamage();
		}
		void _DoBaseDamage()
		{
			if (hitBullet.Health > 0)
			{
				hitBullet.OnHit((int)((float)Damage.GetValue(effectParams) * damageFactor), DamageType);
			}
		}
		void _DoPooledDamage()
		{
			if (DamagePool.HasValue && hitBullet.Health > 0)
			{
				BulletDamagePool damagePool = (BulletDamagePool)effectParams.SourceBullet.ComponentsByID[DamagePool.Value];
				float factor = DamagePoolFactor.GetValue(effectParams) * damageFactor;
				if (damagePool.DamageRemaining > 0)
				{
					int pooledDamage = Mathx.Min(hitBullet.Health, (int)((float)damagePool.DamageRemaining * factor));
					int? num = MaxDamageFromPool?.GetValue(effectParams);
					if (num.HasValue)
					{
						int maxDamageFromPool = num.GetValueOrDefault();
						pooledDamage = Mathx.Min(pooledDamage, maxDamageFromPool);
					}
					hitBullet.OnHit(pooledDamage, DamageType);
					damagePool.DamageRemaining -= (int)Mathx.Ceiling((float)pooledDamage / factor);
				}
			}
		}
	}

	/// <summary>
	/// Damages the hit crew, if any.
	/// </summary>
	private void HitCrew(SpaceCrew hitCrew, HitEffectParams effectParams)
	{
		float damageFactor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, hitCrew);
		if (DoPooledDamageFirst)
		{
			_DoPooledDamage();
			_DoBaseDamage();
		}
		else
		{
			_DoBaseDamage();
			_DoPooledDamage();
		}
		void _DoBaseDamage()
		{
			if (hitCrew.Health > 0)
			{
				hitCrew.OnHit((int)((float)Damage.GetValue(effectParams) * damageFactor));
			}
		}
		void _DoPooledDamage()
		{
			if (DamagePool.HasValue && hitCrew.Health > 0)
			{
				BulletDamagePool damagePool = (BulletDamagePool)effectParams.SourceBullet.ComponentsByID[DamagePool.Value];
				float factor = DamagePoolFactor.GetValue(effectParams) * damageFactor;
				if (damagePool.DamageRemaining > 0)
				{
					int pooledDamage = Mathx.Min(hitCrew.Health, (int)((float)damagePool.DamageRemaining * factor));
					int? num = MaxDamageFromPool?.GetValue(effectParams);
					if (num.HasValue)
					{
						int maxDamageFromPool = num.GetValueOrDefault();
						pooledDamage = Mathx.Min(pooledDamage, maxDamageFromPool);
					}
					hitCrew.OnHit(pooledDamage);
					damagePool.DamageRemaining -= (int)Mathx.Ceiling((float)pooledDamage / factor);
				}
			}
		}
	}
}
