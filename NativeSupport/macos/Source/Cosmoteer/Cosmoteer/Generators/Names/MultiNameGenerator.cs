using System.Text;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// Generates a name using a sequence of sub-generators.
/// </summary>
[SerialDerivedType(TypeName = "Multi")]
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class MultiNameGenerator : NameGenerator
{
	[ReflectiveSerialization(Explicit = true)]
	public class Entry
	{
		[Serialize(Alias = "")]
		public NameGenerator Generator;

		[Serialize(Optional = true)]
		public float Chance = 1f;
	}

	[Serialize]
	public readonly Entry[] SubGenerators;

	[Serialize(Optional = true)]
	public readonly bool AddComma;

	[Serialize(Optional = true)]
	public readonly bool AddSpace = true;

	/// <summary>
	/// Generates a new name.
	/// </summary>
	public override string GenerateName(Rand rand, int maxLength)
	{
		StringBuilder sb = new StringBuilder();
		Entry[] subGenerators = SubGenerators;
		foreach (Entry entry in subGenerators)
		{
			if (rand.Single() > entry.Chance)
			{
				continue;
			}
			if (sb.Length > 0)
			{
				if (AddComma)
				{
					sb.Append(",");
				}
				if (AddSpace)
				{
					sb.Append(' ');
				}
			}
			sb.Append(entry.Generator.GenerateName(rand, maxLength - sb.Length));
		}
		return sb.ToString();
	}
}
