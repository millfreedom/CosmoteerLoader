using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "DeathByDamagePool")]
internal class BulletDeathByDamagePoolRules : BaseBulletDeathRules
{
	[Serialize]
	[PortableHash]
	public ID<BulletComponentRules> DamagePool;

	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDeathByDamagePool component = new BulletDeathByDamagePool(sim, b, this);
		components.Add(ID, component);
		b.Components.Add(component);
	}
}
