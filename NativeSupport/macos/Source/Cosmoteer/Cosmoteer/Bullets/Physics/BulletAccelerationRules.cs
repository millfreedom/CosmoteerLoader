using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Stores rules for a BulletAcceleration component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Acceleration")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletAccelerationRules : BulletComponentRules
{
	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> Acceleration;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableTime> AccelerationOverTime = new Range<ModifiableTime>(0f);

	[Serialize(Optional = true)]
	[PortableHash]
	public AccelerationDirection Direction;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletAcceleration ba = new BulletAcceleration(b, this);
		components.Add(ID, ba);
		b.Components.Add(ba);
	}
}
