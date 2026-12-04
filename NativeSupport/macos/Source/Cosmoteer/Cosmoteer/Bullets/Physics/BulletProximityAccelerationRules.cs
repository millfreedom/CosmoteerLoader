using System.Collections.Generic;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Stores rules for a BulletProximityAcceleration component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ProximityAcceleration")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletProximityAccelerationRules : BulletComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableFloat Range;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Acceleration;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AccelerateTowardsShips = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AccelerateTowardsBullets;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletTargetableRules>[]? AccelerateTowardsBulletCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AccelerateTowardsFriendlies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AccelerateTowardsEnemies = true;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletProximityAcceleration bpa = new BulletProximityAcceleration(b, this);
		components.Add(ID, bpa);
		b.Components.Add(bpa);
	}
}
