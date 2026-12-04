using System;
using Halfling;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Stores a pool of "damage" that can be used by hit effects until it runs out.
/// </summary>
internal class BulletDamagePool : BulletComponent, IBulletComponentFactor
{
	public BulletDamagePoolRules Rules { get; }

	/// <summary>
	/// Gets or sets the amount of damage remaining in the pool
	/// </summary>
	public int DamageRemaining
	{
		get;
		set
		{
			field = Mathx.Max(value, 0);
			DamageRemainingChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public float Factor => Mathx.Max((float)DamageRemaining / (float)InitialDamage, 0f);

	public int BaseDamage => Rules.Damage.GetValue(Bullet, 1f);

	public int InitialDamage => Rules.Damage.GetValue(Bullet, Bullet.EffectScale);

	/// <summary>
	/// Invoked when the <see cref="P:Cosmoteer.Bullets.Hits.BulletDamagePool.DamageRemaining" /> value changes.
	/// </summary>
	public event EventHandler<EventArgs>? DamageRemainingChanged;

	/// <summary>
	/// Creates a new BulletDamagePool component.
	/// </summary>
	public BulletDamagePool(Bullet b, BulletDamagePoolRules rules)
		: base(b)
	{
		Rules = rules;
		DamageRemaining = rules.Damage.GetValue(b, b.EffectScale);
	}
}
