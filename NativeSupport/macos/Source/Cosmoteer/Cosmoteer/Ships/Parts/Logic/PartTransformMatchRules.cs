using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part transform match component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TransformMatch")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTransformMatchRules : OperationalChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> MatchTransformOf;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? MatchLocationSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public Angle? MatchRotationSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ResetTransformWhen;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertResetTransformWhen;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? ResetLocationSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public Angle? ResetRotationSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public Rect? ClampLocationToRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public Circle? ClampLocationToCircle;

	[Serialize(Optional = true)]
	[PortableHash]
	public Arc? ClampRotationToArc;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ToggleOnLocationThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public Angle ToggleOnRotationThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InterpolateLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InterpolateRotation;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTransformMatch(this);
	}
}
