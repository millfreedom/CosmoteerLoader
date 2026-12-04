using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets.Hits;
using Cosmoteer.Simulation;

namespace Cosmoteer.Bullets.Death;

internal class BulletDeathByDamagePool : BaseBulletDeath
{
	public new BulletDeathByDamagePoolRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletDeathByDamagePoolRules>(base.Rules);
		}
	}

	private BulletDamagePool DamagePool => field ?? (field = (BulletDamagePool)Bullet.ComponentsByID[Rules.DamagePool]);

	public BulletDeathByDamagePool(SimRoot sim, Bullet bullet, BulletDeathByDamagePoolRules rules)
		: base(bullet, rules)
	{
		bullet.Activated += OnBulletActivated;
	}

	private void OnBulletActivated(object? sender, EventArgs e)
	{
		Bullet.Activated -= OnBulletActivated;
		if (DamagePool.DamageRemaining <= 0)
		{
			Die(default, increaseCounter: true);
		}
		else
		{
			DamagePool.DamageRemainingChanged += OnDamagePoolValueChanged;
		}
	}

	private void OnDamagePoolValueChanged(object? sender, EventArgs e)
	{
		if (DamagePool.DamageRemaining <= 0)
		{
			Die(default, increaseCounter: true);
		}
	}
}
