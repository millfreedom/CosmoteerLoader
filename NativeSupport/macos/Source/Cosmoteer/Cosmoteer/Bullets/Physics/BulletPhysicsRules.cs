using Cosmoteer.Ships;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Stores rules for a BulletPhysics component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BulletPhysicsRules : BulletComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat LinearDamping = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat AngularDamping = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CollidesWithBullets;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime FrameOfReferenceDuration = Time.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> RandomExtraSpeed = new Range<ModifiableFloat>(0f);
}
