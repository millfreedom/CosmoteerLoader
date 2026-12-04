using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Stores rules for a BulletTargetSearch component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TargetSearch")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletTargetSearchRules : BulletComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableTime Interval;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Range;

	[Serialize]
	[PortableHash]
	public WeaponTargetType[] TargetTypesByPriority;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletTargetableRules>[]? BulletTargetCategories;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletTargetSearch bts = new BulletTargetSearch(b, this);
		components.Add(ID, bts);
		b.Components.Add(bts);
	}
}
