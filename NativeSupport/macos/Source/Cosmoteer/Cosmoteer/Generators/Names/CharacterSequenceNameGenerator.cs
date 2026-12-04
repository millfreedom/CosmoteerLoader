using System;
using System.Text;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// Generates a letter followed by numbers, example "E-423.
/// </summary>
[SerialDerivedType(TypeName = "CharacterSequence")]
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class CharacterSequenceNameGenerator : NameGenerator
{
	[Serialize]
	public readonly string AvailableCharacters;

	[Serialize]
	public readonly int Length;

	/// <summary>
	/// Generates a new name.
	/// </summary>
	public override string GenerateName(Rand rand, int maxLength)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			for (int i = 0; i < Length; i++)
			{
				int index = rand.Int32(0, AvailableCharacters.Length - 1);
				sb.Append(AvailableCharacters[index]);
			}
			return sb.ToString();
		}
	}
}
