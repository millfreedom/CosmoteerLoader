using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartToggleValueSelector" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartToggleValueSelector" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggleValueSelector")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggleValueSelectorRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Toggle;

	/// <summary>
	/// The toggle to use in place of <see cref="F:Cosmoteer.Ships.Parts.Logic.PartToggleValueSelectorRules.Toggle" /> for blueprints, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? BlueprintToggle;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ToggleOffValue;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ToggleOnValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInPhysical = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInBlueprints;

	public override bool HasPhysicalComponent => IncludeInPhysical;

	public override bool HasBlueprintComponent => IncludeInBlueprints;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	public override PartComponent CreateComponent()
	{
		return new PartToggleValueSelector(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartToggleValueSelector(this);
	}
}
