using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.UIToggleModeOverride" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.UIToggleModeOverride" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "UIToggleModeOverride")]
internal class UIToggleModeOverrideRules : PartComponentRules
{
	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.UI.PartUIToggle" /> to override.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> TargetUIToggle;

	/// <summary>
	/// The mode to set the <see cref="F:Cosmoteer.Ships.Parts.Logic.UIToggleModeOverrideRules.TargetUIToggle" /> to when overridden.
	/// </summary>
	[Serialize]
	[PortableHash]
	public int TargetMode;

	/// <summary>
	/// The ID of the component that will trigger the override.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules OverrideTrigger;

	/// <summary>
	/// The ID of the component that will end the override, returning the toggle to its previous value.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules ResetTrigger;

	public override PartComponent CreateComponent()
	{
		return new UIToggleModeOverride(this);
	}
}
