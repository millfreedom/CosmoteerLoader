using System.Collections.Generic;
using Cosmoteer.Bullets.Death;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Stores rules for a BulletTargetable component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Targetable")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletTargetableRules : BaseBulletDeathRules
{
	[Serialize]
	[PortableHash]
	public ModifiableInt Health;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletTargetableRules>? TargetCategory;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ExplosiveDamageAbsorption = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<DamageType>, Range<ModifiableFloat>> DamageResistances = new Dictionary<ID<DamageType>, Range<ModifiableFloat>>();

	/// <summary>
	/// Reads an BulletTargetableRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private BulletTargetableRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		if (reader.TryReadFromPath<ModifiableFloat>("ExplosiveDamageResistance", out var resistances))
		{
			DamageResistances.TryAdd(DamageType.Explosive, resistances);
		}
	}

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletTargetable bt = new BulletTargetable(b, this, bp);
		components.Add(ID, bt);
		b.Components.Add(bt);
	}
}
