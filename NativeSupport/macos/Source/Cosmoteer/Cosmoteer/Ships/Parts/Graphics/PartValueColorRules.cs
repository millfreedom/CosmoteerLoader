using Cosmoteer.Ships.Parts.Logic;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartValueColor" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Graphics.PartValueColor" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueColor")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueColorRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public ComponentValueReferenceRules? RedFrom;

	[Serialize(Optional = true)]
	public ComponentValueReferenceRules? GreenFrom;

	[Serialize(Optional = true)]
	public ComponentValueReferenceRules? BlueFrom;

	[Serialize(Optional = true)]
	public ComponentValueReferenceRules? AlphaFrom;

	[Serialize(Optional = true)]
	public Color Default = Color.White;

	public override PartComponent CreateComponent()
	{
		return new PartValueColor(this);
	}
}
