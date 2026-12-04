using System;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// Stores rules for a circular part collider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CircleCollider")]
[ReflectivePortableHashing(Explicit = true)]
internal class CircleColliderRules : BaseColliderRules
{
	[Serialize]
	[PortableHash]
	public float Radius;

	/// <summary>
	/// Returns the weight of this collider.
	/// </summary>
	public override float GetWeight()
	{
		float density = Density ?? PartRules.Density;
		return Radius.Squared() * (float)Math.PI * density;
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CircleCollider(this);
	}
}
