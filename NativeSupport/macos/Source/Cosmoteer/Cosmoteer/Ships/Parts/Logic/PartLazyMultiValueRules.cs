using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartLazyMultiValue" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartLazyMultiValue" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "LazyMultiValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartLazyMultiValueRules : BasePartMultiValueRules
{
	public override PartComponent CreateComponent()
	{
		return new PartLazyMultiValue(this);
	}
}
