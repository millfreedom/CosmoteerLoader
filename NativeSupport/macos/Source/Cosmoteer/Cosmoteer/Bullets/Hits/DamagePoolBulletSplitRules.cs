using Cosmoteer.Data;
using Cosmoteer.Simulation.HitEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Rules for splitting a bullet into multiple smaller bullets based on used damage from a <see cref="T:Cosmoteer.Bullets.Hits.BulletDamagePool" />.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class DamagePoolBulletSplitRules
{
	[Serialize]
	[PortableHash]
	public ID<BulletComponentRules> DamagePool;

	[Serialize]
	[PortableHash]
	public int DamagePerSplit;

	[Serialize]
	[PortableHash]
	public SpawnBulletsEffectRules SpawnEffect;

	public DamagePoolBulletSplitData GetData(Bullet bullet)
	{
		BulletDamagePool pool = (BulletDamagePool)bullet.ComponentsByID[DamagePool];
		int unsplitDamage = (pool.InitialDamage - pool.DamageRemaining) % DamagePerSplit;
		return new DamagePoolBulletSplitData(pool, pool.DamageRemaining + unsplitDamage);
	}

	public void DoEffect(HitEffectParams hitParams, DamagePoolBulletSplitData data)
	{
		int splittableValue = data.PreHitValue - data.Pool.DamageRemaining;
		int splits = splittableValue / DamagePerSplit;
		if (splits == 0)
		{
			return;
		}
		int damagePerProjectile = data.Pool.DamageRemaining / (splits + 1);
		if (damagePerProjectile <= 0)
		{
			return;
		}
		using HitEffectParams spawnHitParams = HitEffectParams.AllocClone(hitParams);
		spawnHitParams.EffectScale = (float)damagePerProjectile / (float)data.Pool.BaseDamage;
		for (int i = 0; i < splits; i++)
		{
			SpawnEffect.DoEffect(spawnHitParams);
		}
		data.Pool.DamageRemaining = damagePerProjectile;
	}
}
