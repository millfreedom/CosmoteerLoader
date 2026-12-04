using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// Stores rules for a crew source component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CrewSource")]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewSourceRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public int Crew;

	[Serialize(Optional = true)]
	[PortableHash]
	public Rect? IdleRect;

	[Serialize(Optional = true)]
	public Range<float> ColorSRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> ColorVRange = new Range<float>(0f, 1f);

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CrewSource(this);
	}
}
