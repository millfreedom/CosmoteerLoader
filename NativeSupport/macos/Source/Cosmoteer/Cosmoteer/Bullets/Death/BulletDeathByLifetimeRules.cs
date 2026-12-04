using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Stores the rules for a BulletDeathByLifetime component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathByLifetime")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDeathByLifetimeRules : BaseBulletDeathRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat>? Lifetime;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? HasTarget;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		if (HasTarget.HasValue)
		{
			bool hasTarget = bp.Target != null;
			if (hasTarget != HasTarget.Value)
			{
				return;
			}
		}
		BulletDeathByLifetime bdbl = new BulletDeathByLifetime(sim, b, this);
		components.Add(ID, bdbl);
		b.Components.Add(bdbl);
	}
}
