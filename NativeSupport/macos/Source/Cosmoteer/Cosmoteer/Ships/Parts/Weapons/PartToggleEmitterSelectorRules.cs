using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Weapons.PartToggleEmitterSelector" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Weapons.PartToggleEmitterSelector" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggleEmitterSelector")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggleEmitterSelectorRules : ChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Toggle;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ToggleOffEmitter;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ToggleOnEmitter;

	public override PartComponent CreateComponent()
	{
		return new PartToggleEmitterSelector(this);
	}
}
