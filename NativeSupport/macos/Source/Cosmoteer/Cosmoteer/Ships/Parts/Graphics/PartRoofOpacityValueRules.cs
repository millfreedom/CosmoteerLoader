using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part roof opacity value component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RoofOpacity")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRoofOpacityValueRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public Range<float> InputRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> OutputRange = new Range<float>(0f, 1f);

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartRoofOpacityValue(this);
	}
}
