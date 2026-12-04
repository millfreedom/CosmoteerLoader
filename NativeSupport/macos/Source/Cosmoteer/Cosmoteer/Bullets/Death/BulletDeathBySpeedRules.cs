using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Stores rules for a DeathBySpeed component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathBySpeed")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDeathBySpeedRules : BaseBulletDeathRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? MinSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? MaxSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RelativeToFrameOfReference;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDeathBySpeed bdbs = new BulletDeathBySpeed(b, this);
		components.Add(ID, bdbs);
		b.Components.Add(bdbs);
	}
}
