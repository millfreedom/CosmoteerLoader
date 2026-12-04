using Cosmoteer.Data;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// Stores rules for a PartToggleEffects component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggleEffects")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggleEffectsRules : ChainablePartComponentRules
{
	[Serialize]
	public ID<PartComponentRules> Toggle;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ToggledOnMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ToggledOffMediaEffects;

	[Serialize(Optional = true)]
	public bool AnchorMediaEffects;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartToggleEffects(this);
	}
}
