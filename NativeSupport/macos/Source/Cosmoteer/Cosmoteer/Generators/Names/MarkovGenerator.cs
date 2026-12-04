using System;
using System.IO;
using System.Text;
using Halfling;
using Halfling.Generation;
using Halfling.IO;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Names;

/// <summary>
/// Generates random names using a Markov chain.
/// </summary>
[SerialDerivedType(TypeName = "Markov")]
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class MarkovGenerator : NameGenerator
{
	public readonly MarkovChain<char> MarkovChain;

	[Serialize(Optional = true)]
	public readonly int MinLength = 1;

	[Serialize(Optional = true)]
	public readonly int MaxLength = int.MaxValue;

	[Serialize(Optional = true)]
	public readonly int MaxConsecutiveConsonants = int.MaxValue;

	/// <summary>
	/// Reads a MarkovGenerator from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MarkovGenerator(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		AbsolutePath markovFile = reader.ReadFromPath<AbsolutePath>("MarkovFile");
		using BinaryReader fileReader = new BinaryReader(File.OpenRead(App.Platform?.ResolveAssetPath(markovFile) ?? markovFile));
		MarkovChain = App.BinarySerializer.Read<MarkovChain<char>>(fileReader);
	}

	/// <summary>
	/// Generates a new name.
	/// </summary>
	public override string GenerateName(Rand rand, int maxLength)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		string word;
		do
		{
			StringBuilder sb = new StringBuilder();
			char next;
			while ((next = MarkovChain.GetNextValue(sb, rand)) != '\0')
			{
				sb.Append(next);
			}
			sb[0] = char.ToUpper(sb[0]);
			word = sb.ToString();
		}
		while (!ValidateWord(word, maxLength));
		return word;
	}

	/// <summary>
	/// Returns whether the specified word is valid.
	/// </summary>
	private bool ValidateWord(string word, int maxLength)
	{
		if (word.Length < MinLength || word.Length > MaxLength || word.Length > maxLength)
		{
			return false;
		}
		int consonants = 0;
		foreach (char c in word)
		{
			if (IsConsonant(c))
			{
				consonants++;
				if (consonants > MaxConsecutiveConsonants)
				{
					return false;
				}
			}
			else
			{
				consonants = 0;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified character is a consonant.
	/// </summary>
	private static bool IsConsonant(char c)
	{
		switch (c)
		{
		case 'A':
		case 'E':
		case 'I':
		case 'O':
		case 'U':
		case 'a':
		case 'e':
		case 'i':
		case 'o':
		case 'u':
			return false;
		default:
			return true;
		}
	}
}
