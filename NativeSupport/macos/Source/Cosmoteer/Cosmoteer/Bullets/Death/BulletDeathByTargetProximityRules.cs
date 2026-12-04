using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Stores the rules for a BulletDeathByTargetProximity component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathByTargetProximity")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDeathByTargetProximityRules : BaseBulletDeathRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Proximity = 0f;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDeathByTargetProximity bdbtp = new BulletDeathByTargetProximity(b, this);
		components.Add(ID, bdbtp);
		b.Components.Add(bdbtp);
	}
}
