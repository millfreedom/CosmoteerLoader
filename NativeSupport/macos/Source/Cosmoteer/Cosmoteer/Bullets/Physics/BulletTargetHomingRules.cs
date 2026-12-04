using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Stores rules for a BulletTargetHoming component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TargetHoming")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletTargetHomingRules : BulletComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableAngle TurnVelocity;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ModifiesLinearVelocity;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AvoidanceRaycastDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TargetLeadPrediction;

	[Serialize(Optional = true)]
	[PortableHash]
	public float VelocityCompensation;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AvoidsEnemies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AvoidsFriendlies = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AvoidsJunk;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AvoidsStructural;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AvoidsOperational = true;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletTargetHoming bth = new BulletTargetHoming(b, this);
		components.Add(ID, bth);
		b.Components.Add(bth);
	}
}
