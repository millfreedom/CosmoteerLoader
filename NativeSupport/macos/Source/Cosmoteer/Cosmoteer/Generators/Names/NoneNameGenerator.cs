using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// "Generates" an empty string.
/// </summary>
[SerialDerivedType(TypeName = "None")]
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class NoneNameGenerator : NameGenerator
{
	/// <summary>
	/// Generates a new name.
	/// </summary>
	public override string GenerateName(Rand rand, int maxLength)
	{
		return "";
	}
}
