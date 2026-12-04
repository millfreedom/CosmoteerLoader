using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Stores rules for a BulletSameShipRetarget component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SameShipRetarget")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletSameShipRetargetRules : BulletComponentRules
{
	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletSameShipRetarget bssr = new BulletSameShipRetarget(b);
		components.Add(ID, bssr);
		b.Components.Add(bssr);
	}
}
