using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Stores rules for a BulletDamagePool component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DamagePool")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDamagePoolRules : BulletComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableInt Damage;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDamagePool bdp = new BulletDamagePool(b, this);
		components.Add(ID, bdp);
	}
}
