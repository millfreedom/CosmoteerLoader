using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// Picks a name at random from a list of names.
/// </summary>
[SerialDerivedType(TypeName = "NameList")]
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class NameListGenerator : NameGenerator
{
	[Serialize]
	public readonly string[] Names;

	/// <summary>
	/// Generates a new name.
	/// </summary>
	public override string GenerateName(Rand rand, int maxLength)
	{
		string name;
		do
		{
			name = rand.SelectElement(Names);
		}
		while (name.Length > maxLength);
		return name;
	}
}
