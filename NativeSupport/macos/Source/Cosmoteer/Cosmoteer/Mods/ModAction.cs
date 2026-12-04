using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// The base class for "actions" that a mod can apply to the game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Action", ValueFieldName = "")]
internal abstract class ModAction
{
	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public abstract void ApplyAction(OTFile rulesFile);
}
