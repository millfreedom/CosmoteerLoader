using System;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Death;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Overrides the remaining lifetime of a bullet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "OverrideBulletLifetime")]
[ReflectivePortableHashing(Explicit = true)]
internal class OverrideBulletLifetimeEffectRules : HitEffectRules
{
	public enum LifetimeMode
	{
		Set,
		Min,
		Max
	}

	[Serialize]
	[PortableHash]
	public ID<BulletComponentRules> LifetimeComponent;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Lifetime;

	[Serialize(Optional = true)]
	[PortableHash]
	public LifetimeMode Mode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? HasTarget;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (effectParams.SourceBullet != null && effectParams.SourceBullet.ComponentsByID.TryGetValue(LifetimeComponent, out IBulletComponent bc))
		{
			BulletDeathByLifetime bdbl = (BulletDeathByLifetime)bc;
			float lifetime = Lifetime.GetValue(effectParams.SourceBullet, effectParams.EffectScale);
			switch (Mode)
			{
			case LifetimeMode.Set:
				bdbl.LifetimeRemaining = lifetime;
				break;
			case LifetimeMode.Min:
				bdbl.LifetimeRemaining = Mathx.Min(bdbl.LifetimeRemaining, lifetime);
				break;
			case LifetimeMode.Max:
				bdbl.LifetimeRemaining = Mathx.Max(bdbl.LifetimeRemaining, lifetime);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}
}
