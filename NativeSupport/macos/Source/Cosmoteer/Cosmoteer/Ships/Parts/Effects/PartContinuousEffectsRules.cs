using Cosmoteer.Data;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// Stores rules for a PartContinuousEffects component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ContinuousEffects")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartContinuousEffectsRules : OperationalChainablePartComponentRules
{
	[Serialize]
	public MultiMediaEffectRules MediaEffects;

	[Serialize(Optional = true)]
	public ModifiableFloat MediaEffectsIntensityFactor = 1f;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? FactorMediaEffectsIntensityWith;

	[Serialize(Optional = true)]
	public float? IntensityTweenDuration;

	[Serialize(Optional = true)]
	public float? MinMediaEffectsIntensity;

	[Serialize(Optional = true)]
	public float? MaxMediaEffectsZoom;

	[Serialize(Optional = true)]
	public bool MediaEffectsRequireShipInView = true;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? GetColorFrom;

	[Serialize(Optional = true)]
	public bool ParentToShip;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? StartMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? EndMediaEffects;

	[Serialize(Optional = true)]
	public bool UpdateMediaBuffs;

	[Serialize(Optional = true)]
	public bool PlayEndMediaOnNonOperational = true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartContinuousEffects(this);
	}
}
