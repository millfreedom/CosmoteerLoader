using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for PartTransformLerp.cs
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TransformLerp")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTransformLerpRules : OperationalChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ValueFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2 StartLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2 EndLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Direction StartRotation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Direction EndRotation;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTransformLerp(this);
	}
}
