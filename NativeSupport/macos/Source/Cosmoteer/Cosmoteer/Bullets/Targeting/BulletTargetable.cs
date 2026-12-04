using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets.Death;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Physics2D.Dynamics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Makes a bullet targetable by weapons.
/// </summary>
internal class BulletTargetable : BaseBulletDeath, IBulletComponentFactor
{
	private int? _geoKey;

	/// <summary>
	/// Gets the amount of damage applied to this bullet targetable as a fraction of its maximum health.
	/// </summary>
	public float DamageFraction => 1f - (float)Health / (float)InitialHealth;

	public int InitialHealth { get; }

	/// <summary>
	/// Gets the rules for this BulletTargetable.
	/// </summary>
	public new BulletTargetableRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletTargetableRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the amount of health that this bullet has remaining.
	/// </summary>
	[Serialize(Alias = "_health")]
	public int Health { get; private set; }

	/// <summary>
	/// Gets the factor provided by this bullet component.
	/// </summary>
	float IBulletComponentFactor.Factor => Mathx.Max((float)Health / (float)Rules.Health.GetValue(Bullet, Bullet.EffectScale), 0f);

	/// <summary>
	/// Creates a new BulletTargetable component.
	/// </summary>
	public BulletTargetable(Bullet b, BulletTargetableRules rules, BulletParams bp)
		: base(b, rules)
	{
		InitialHealth = (int)Mathx.Ceiling(rules.Health.GetValue(b, bp.EffectScale));
		Health = (int)((float)InitialHealth * bp.HealthFraction);
		FixedUpdateBucket = 2;
		Bullet.Physics.CreatedBody += OnCreatedBody;
		Bullet.Physics.DestroyingBody += OnDestroyingBody;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Health.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Should be called when this bullet is hit by a weapon.
	/// </summary>
	public void OnHit(int damage, ID<DamageType>? damageType = null)
	{
		if (!Bullet.IsMarkedForDestruction)
		{
			float resistance = ((!damageType.HasValue) ? 0f : GetDamageResistance(damageType.Value));
			int damageAfterResistance = (int)Mathx.Ceiling((float)damage * (1f - resistance));
			Health -= damageAfterResistance;
			if (Health <= 0)
			{
				Die();
			}
		}
	}

	/// <summary>
	/// Returns whether this BulletTargetable matches the specified array of categories.
	/// </summary>
	public bool MatchesCategories(ID<BulletTargetableRules>[] categories)
	{
		if (categories == null)
		{
			throw new ArgumentNullException("categories");
		}
		if (!Rules.TargetCategory.HasValue)
		{
			return false;
		}
		for (int i = 0; i < categories.Length; i++)
		{
			if (Rules.TargetCategory.Value == categories[i])
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this BulletTargetable matches the specified set of categories.
	/// </summary>
	public bool MatchesCategories(HashSet<ID<BulletTargetableRules>> categories)
	{
		if (categories == null)
		{
			throw new ArgumentNullException("categories");
		}
		if (!Rules.TargetCategory.HasValue)
		{
			return false;
		}
		return categories.Contains(Rules.TargetCategory.Value);
	}

	/// <summary>
	/// Called when the physics component has created the physics body.
	/// </summary>
	private void OnCreatedBody(object? sender, EventArgs e)
	{
		object userData = Bullet.Physics.Body.UserData;
		if (userData != null)
		{
			if (userData is BulletData data)
			{
				data.Targetable = this;
			}
		}
		else
		{
			Bullet.Physics.Body.UserData = new BulletData
			{
				Targetable = this
			};
		}
		for (int i = 0; i < Bullet.Physics.Body.FixtureList.Count; i++)
		{
			Fixture f = Bullet.Physics.Body.FixtureList[i];
			f.CollisionCategories |= Category.Cat7;
			f.CollidesWith |= Category.Cat8;
		}
		_geoKey = Sim.Bullets.TargetableBullets.AddGetKey(this, Bullet.Physics.Body.WorldCenter);
	}

	/// <summary>
	/// Called when the physics component is about to destroy the physics body.
	/// </summary>
	private void OnDestroyingBody(object? sender, EventArgs e)
	{
		Bullet.Physics.Body.UserData = null;
		Sim.Bullets.TargetableBullets.Remove(_geoKey.Value);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (_geoKey.HasValue)
		{
			Sim.Bullets.TargetableBullets.Move(_geoKey.Value, Bullet.Physics.Body.WorldCenter);
		}
	}

	/// <summary>
	/// Gets whether a particle barrier to be set when the bullet is killed by this component.
	/// </summary>
	protected override bool SetsBarrierOnDeath()
	{
		return true;
	}

	/// <summary>
	/// Returns the damage resistance of this part.
	/// </summary>
	public float GetDamageResistance(ID<DamageType> damageType)
	{
		if (Rules.DamageResistances.TryGetValue(damageType, out Range<ModifiableFloat> value))
		{
			return Mathx.Lerp(value.Min.GetValue(Bullet, Bullet.EffectScale), value.Max.GetValue(Bullet, Bullet.EffectScale), DamageFraction);
		}
		return 0f;
	}
}
