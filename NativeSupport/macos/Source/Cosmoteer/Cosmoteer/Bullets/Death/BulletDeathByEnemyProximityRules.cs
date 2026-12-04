using System.Collections.Generic;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Stores rules for a BulletDeathByEnemyProximity component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathByEnemyProximity")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDeathByEnemyProximityRules : BaseBulletDeathRules
{
	[Serialize]
	[PortableHash]
	public ModifiableTime Interval;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Range;

	[Serialize]
	[PortableHash]
	public ModifiableFloat StartDelay;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat AccumulateThreshold = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat AccumulateRate = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DeaccumulateRate = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DetectsShips = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DetectsBullets;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletTargetableRules>[]? DetectsBulletCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> OutputFactorRange = new Range<float>(0f, 1f);

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDeathByEnemyProximity bdbep = new BulletDeathByEnemyProximity(b, this);
		components.Add(ID, bdbep);
		b.Components.Add(bdbep);
	}
}
