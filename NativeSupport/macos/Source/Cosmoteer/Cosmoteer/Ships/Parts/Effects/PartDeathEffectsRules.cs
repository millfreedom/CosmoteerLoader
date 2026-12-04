using Cosmoteer.Data;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// Stores rules for a PartDeathEffects component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathEffects")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDeathEffectsRules : OperationalChainablePartComponentRules
{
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
	[PortableHash]
	public ID<PartComponentRules>? FactorHitEffectsWith;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool WhenSalvaged;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time SuppressWhenSpawnedFromDestroyedTime = 0.5f;

	/// <summary>
	/// Creates a new PartDeathEffectsRules.
	/// </summary>
	public PartDeathEffectsRules()
	{
		IncludeWhenUnderConstruction = true;
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDeathEffects(this);
	}
}
