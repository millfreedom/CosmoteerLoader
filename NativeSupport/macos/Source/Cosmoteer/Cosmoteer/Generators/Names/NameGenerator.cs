using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// The base class for objects that generate random names.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
internal abstract class NameGenerator
{
	/// <summary>
	/// Generates a new name.
	/// </summary>
	public abstract string GenerateName(Rand rand, int maxLength);
}
