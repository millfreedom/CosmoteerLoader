using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Stores rules for a BulletPenetratingHit component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PenetratingHit")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletPenetratingHitRules : BulletComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Penetration = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? PenetrationSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesOperational = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesStructural = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesShields = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesFriendlies;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<PartCategory>, float>? PartCategoryPenetrationFactors;

	[Serialize(Optional = true)]
	[PortableHash]
	public float OperationalPenetrationFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float StructuralPenetrationFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ShieldPenetrationFactor = 1f;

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
	public HitRules? PenetratingOperational;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? PenetratingStructural;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? FinishedPenetratingOperational;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? FinishedPenetratingStructural;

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

	/// <summary>
	/// Whether the hit will calculate world-space part hit normals.
	/// </summary>
	[Serialize(Optional = true)]
	public bool CalculateWorldHitNormals;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletPenetratingHit bph = new BulletPenetratingHit(b, this);
		components.Add(ID, bph);
		b.Components.Add(bph);
	}
}
