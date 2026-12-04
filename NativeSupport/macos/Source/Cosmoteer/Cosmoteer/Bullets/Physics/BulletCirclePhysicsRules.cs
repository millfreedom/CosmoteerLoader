using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Stores rules for a BulletCirclePhysics component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CirclePhysics")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletCirclePhysicsRules : BulletPhysicsRules
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	[PortableHash]
	public float Density;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletCirclePhysics physics = new BulletCirclePhysics(sim, b, this, bp.InheritedVelocity, bp.FrameOfReference);
		components.Add(ID, physics);
		b.Components.Add(physics);
	}
}
