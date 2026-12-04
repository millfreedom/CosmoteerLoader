using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a fan arc controller component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FanArcController")]
[ReflectivePortableHashing(Explicit = true)]
internal class FanArcControllerRules : OperationalChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> GetTargetFrom;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules>[] FanComponents;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle MinArc = Angle.Zero;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle MaxArc = Angle.ThreeSixty;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle DefaultArc = Angle.Zero;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ArcSizeFactor = 1f;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new FanArcController(this);
	}
}
