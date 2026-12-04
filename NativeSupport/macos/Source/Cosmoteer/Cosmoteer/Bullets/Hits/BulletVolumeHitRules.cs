using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Hits;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "VolumeHit")]
internal class BulletVolumeHitRules : BulletComponentRules
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter BulletCollisions = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletComponentRules>? FactorEffectsWith;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletComponentRules>? BeamAttenuationDamagePool;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool FactorEffectsByDistance = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool FactorMediaIntensityByDistance = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? HitBullet;

	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletVolumeHit component = new BulletVolumeHit(b, this);
		components.Add(ID, component);
		b.Components.Add(component);
	}
}
