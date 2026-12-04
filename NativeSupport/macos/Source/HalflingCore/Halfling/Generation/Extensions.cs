using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Halfling.Random;

namespace Halfling.Generation;

/// <summary>
/// Contains extension methods for the Halfling.Generation namespace.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Wraps a String class as an IReadOnlyList.
	/// </summary>
	private class StringWrapper : IReadOnlyList<char>, IEnumerable<char>, IEnumerable, IReadOnlyCollection<char>
	{
		private readonly string _string;

		public int Count => _string.Length;

		public char this[int index] => _string[index];

		public StringWrapper(string str)
		{
			_string = str;
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public IEnumerator<char> GetEnumerator()
		{
			return _string.GetEnumerator();
		}
	}

	/// <summary>
	/// Wraps a StringBuilder class as an IReadOnlyList.
	/// </summary>
	private class StringBuilderWrapper : IReadOnlyList<char>, IEnumerable<char>, IEnumerable, IReadOnlyCollection<char>
	{
		private readonly StringBuilder _sb;

		public int Count => _sb.Length;

		public char this[int index] => _sb[index];

		public StringBuilderWrapper(StringBuilder sb)
		{
			_sb = sb;
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public IEnumerator<char> GetEnumerator()
		{
			for (int i = 0; i < _sb.Length; i++)
			{
				yield return _sb[i];
			}
		}
	}

	/// <summary>
	/// Learns a single word, adding its frequencies to the frequency table.
	/// </summary>
	public static void Learn(this MarkovChain<char> markovChain, string word)
	{
		if (markovChain == null)
		{
			throw new ArgumentNullException("markovChain");
		}
		if (word == null)
		{
			throw new ArgumentNullException("word");
		}
		markovChain.Learn(new StringWrapper(word));
	}

	/// <summary>
	/// Learns a single word, adding its frequencies to the frequency table.
	/// </summary>
	public static void Learn(this MarkovChain<char> markovChain, StringBuilder word)
	{
		if (markovChain == null)
		{
			throw new ArgumentNullException("markovChain");
		}
		if (word == null)
		{
			throw new ArgumentNullException("word");
		}
		markovChain.Learn(new StringBuilderWrapper(word));
	}

	/// <summary>
	/// Returns the next value to add to the specified word-in-progress.
	/// </summary>
	/// <param name="wordSoFar">The word as generated so far.</param>
	/// <param name="rand">An implementation of Rand used to determine the next value.</param>
	public static char GetNextValue(this MarkovChain<char> markovChain, string wordSoFar, Rand rand)
	{
		if (markovChain == null)
		{
			throw new ArgumentNullException("markovChain");
		}
		if (wordSoFar == null)
		{
			throw new ArgumentNullException("wordSoFar");
		}
		return markovChain.GetNextValue(new StringWrapper(wordSoFar), rand);
	}

	/// <summary>
	/// Returns the next value to add to the specified word-in-progress.
	/// </summary>
	/// <param name="wordSoFar">The word as generated so far.</param>
	/// <param name="rand">An implementation of Rand used to determine the next value.</param>
	public static char GetNextValue(this MarkovChain<char> markovChain, StringBuilder wordSoFar, Rand rand)
	{
		if (markovChain == null)
		{
			throw new ArgumentNullException("markovChain");
		}
		if (wordSoFar == null)
		{
			throw new ArgumentNullException("wordSoFar");
		}
		return markovChain.GetNextValue(new StringBuilderWrapper(wordSoFar), rand);
	}
}
