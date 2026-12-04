using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Stores rules for a BulletSimpleHit component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SimpleHit")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletSimpleHitRules : BulletComponentRules
{
	[Serialize(Optional = true, AlternateAliases = new string[] { "SourceShipLowCollisions" })]
	[PortableHash]
	public bool FriendlyShipLowCollisions = true;

	[Serialize(Optional = true, AlternateAliases = new string[] { "SourceShipHighCollisions" })]
	[PortableHash]
	public bool FriendlyShipHighCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NonFriendlyShipLowCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NonFriendlyShipHighCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time? SourcePartCollisionDelay;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter ShieldCollisions = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		TargetedFriendlies = true,
		Self = false
	};

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter BulletCollisions = new EffectFilter(EffectFilter.Defaults.CollisionsOff);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesBullets;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter CrewCollisions = new EffectFilter(EffectFilter.Defaults.CollisionsOff);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesCrew;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletComponentRules>? FactorEffectsWith;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitOperational;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitStructural;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitShield;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitFriendly;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitBullet;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitCrew;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool HitsFriendlyStructure;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreStructureUnlessTargeted = true;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletSimpleHit bsh = new BulletSimpleHit(b, this);
		components.Add(ID, bsh);
		b.Components.Add(bsh);
	}
}
