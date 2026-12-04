using Cosmoteer.Bullets.Hits;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// The base class for rules for bullet components that cause self-death.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BaseBulletDeathRules : BulletComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public HitRules? OnDeath;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletComponentRules>? FactorEffectsWith;
}
