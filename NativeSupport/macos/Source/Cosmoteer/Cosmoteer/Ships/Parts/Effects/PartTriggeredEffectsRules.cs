using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// Stores rules for a PartTriggeredEffects component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TriggeredEffects")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTriggeredEffectsRules : ChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	[Serialize(Optional = true)]
	public ModifiableFloat MediaEffectsFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat HitEffectsFactor = 1f;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? FactorMediaEffectsWith;

	[Serialize(Optional = true)]
	public float? MinMediaEffectsIntensity;

	[Serialize(Optional = true)]
	public float? MaxMediaEffectsZoom;

	[Serialize(Optional = true)]
	public bool MediaEffectsRequireShipInView = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? FactorHitEffectsWith;

	[Serialize(Optional = true)]
	public bool AnchorMediaEffects;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTriggeredEffects(this);
	}
}
