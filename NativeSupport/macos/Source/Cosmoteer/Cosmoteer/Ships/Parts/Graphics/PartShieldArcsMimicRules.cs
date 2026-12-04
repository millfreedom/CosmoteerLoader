using Cosmoteer.Data;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartShieldArcsMimic" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Graphics.PartShieldArcsMimic" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ShieldArcsMimic")]
internal class PartShieldArcsMimicRules : OperationalChainablePartComponentRules
{
	[Serialize]
	public ID<PartComponentRules> Shield;

	[Serialize]
	public MultiMediaEffectRules ContinuousEffects;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? FactorMediaEffectsIntensityWith;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? FactorRedVertexColorWith;

	/// <summary>
	/// Whether the media effect fade start time should be set to the start time of <see cref="F:Cosmoteer.Ships.Parts.Graphics.PartShieldArcsMimicRules.Shield" />'s effects.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MimicFadeInStartTime = true;

	public override PartComponent CreateComponent()
	{
		return new PartShieldArcsMimic(this);
	}
}
