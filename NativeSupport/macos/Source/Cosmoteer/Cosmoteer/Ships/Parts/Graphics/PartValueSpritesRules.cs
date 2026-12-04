using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartValueSprites" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Graphics.PartValueSprites" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueSprites")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueSpritesRules : BasePartValueSpritesRules
{
	[Serialize]
	public ComponentValueReferenceRules ValueFrom;

	public override PartComponent CreateComponent()
	{
		return new PartValueSprites(this);
	}
}
