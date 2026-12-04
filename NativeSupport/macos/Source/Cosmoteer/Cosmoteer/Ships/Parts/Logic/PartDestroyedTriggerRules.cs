using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartDestroyedTrigger" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartDestroyedTrigger" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "DestroyedTrigger")]
internal class PartDestroyedTriggerRules : PartComponentRules
{
	public override PartComponent CreateComponent()
	{
		return new PartDestroyedTrigger(this);
	}
}
