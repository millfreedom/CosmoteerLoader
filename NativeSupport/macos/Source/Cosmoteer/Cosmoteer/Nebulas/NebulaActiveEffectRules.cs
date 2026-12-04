using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Nebulas;

/// <summary>
/// The base class for nebula effects that are actively applied to objects within the nebula.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class NebulaActiveEffectRules
{
	/// <summary>
	/// Called every tick to handle the nebula's active effects.
	/// </summary>
	public abstract void DoEffects(SimRoot sim, SimNebulasManager nebulas, NebulaTypeRules nebulaType, ref object? effectsState);
}
