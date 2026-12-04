using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Generation;

/// <summary>
/// Stores a frequency table usable in the creation of Markov chains.
/// Supports "learning" the frequency table from "words".
/// </summary>
public class MarkovChain<T> : IGenericSerializable where T : notnull, new()
{
	/// <summary>
	/// Stores a sub-chain of sequential values.
	/// </summary>
	private readonly struct SubChain : IEquatable<SubChain>, IGenericSerializable
	{
		private readonly T[] _values;

		private readonly int _hash;

		/// <summary>
		/// Creates a new SubChain of the specified values.
		/// </summary>
		public SubChain(IReadOnlyList<T> word, int start, int count)
		{
			_values = new T[count];
			_hash = 17;
			for (int i = 0; i < count; i++)
			{
				int index = i + start;
				T val = ((index >= 0 && index < word.Count) ? word[index] : new T());
				_values[i] = val;
				int valHash = val.GetHashCode();
				_hash = _hash * 23 + valHash;
			}
		}

		/// <summary>
		/// Reads a SubChain from the specified GenericSerialReader.
		/// </summary>
		[GenericConstructor]
		private SubChain(GenericSerialReader reader, MemberInfo member, ProgressTracker? pt)
		{
			_values = reader.Read<T[]>(ReadFlags.None, pt);
			_hash = 17;
			for (int i = 0; i < _values.Length; i++)
			{
				int valHash = _values[i].GetHashCode();
				_hash = _hash * 23 + valHash;
			}
		}

		/// <summary>
		/// Returns whether this SubChain is equal to the specified SubChain.
		/// </summary>
		public bool Equals(SubChain other)
		{
			if (other._values == _values)
			{
				return true;
			}
			if (other._values.Length != _values.Length)
			{
				return false;
			}
			for (int i = 0; i < _values.Length; i++)
			{
				if (!EqualityComparer<T>.Default.Equals(other._values[i], _values[i]))
				{
					return false;
				}
			}
			return true;
		}

		/// <summary>
		/// Returns whether this SubChain is equal to the specified object.
		/// </summary>
		public override bool Equals(object? obj)
		{
			if (obj is SubChain sc)
			{
				return Equals(sc);
			}
			return false;
		}

		/// <summary>
		/// Returns the hash code for this SubChain.
		/// </summary>
		public override int GetHashCode()
		{
			return _hash;
		}

		/// <summary>
		/// Returns the string representation of this SubChain.
		/// </summary>
		public override string ToString()
		{
			StringBuilder sb = new StringBuilder();
			T[] values = _values;
			foreach (T val in values)
			{
				if (sb.Length > 0)
				{
					sb.Append(',');
				}
				sb.Append(val);
			}
			return sb.ToString();
		}

		/// <summary>
		/// Writes this object to the specified GenericSerialWriter.
		/// </summary>
		void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
		{
			writer.Write(_values, typeof(T[]), WriteFlags.None, progressTracker);
		}
	}

	private readonly Dictionary<SubChain, Dictionary<T, int>> _frequencies;

	/// <summary>
	/// Gets the "order" of this MarkovChain; that is, the number of sequential values that
	/// are mapped to the frequency of the next value.
	/// </summary>
	public int Order { get; }

	/// <summary>
	/// Creates a new MarkovChain that starts without any learning data.
	/// </summary>
	/// <param name="order">
	/// The "order" of this MarkovChain; that is, the number of sequential values that
	/// are mapped to the frequency of the next value.
	/// </param>
	public MarkovChain(int order)
	{
		if (order <= 0)
		{
			throw new ArgumentOutOfRangeException("order");
		}
		Order = order;
		_frequencies = new Dictionary<SubChain, Dictionary<T, int>>();
	}

	/// <summary>
	/// Reads a MarkovChain from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private MarkovChain(GenericSerialReader reader)
	{
		Order = reader.ReadFromPath<int>("Order");
		_frequencies = reader.ReadFromPath<Dictionary<SubChain, Dictionary<T, int>>>("Frequencies");
	}

	/// <summary>
	/// Learns a single word, adding its frequencies to the frequency table.
	/// </summary>
	public void Learn(IReadOnlyList<T> word)
	{
		if (word == null)
		{
			throw new ArgumentNullException("word");
		}
		int length = word.Count;
		for (int i = 0; i < length; i++)
		{
			SubChain prev = new SubChain(word, i - Order, Order);
			T next = word[i];
			AddOneCount(prev, next);
		}
		AddOneCount(new SubChain(word, length - Order, Order), new T());
	}

	/// <summary>
	/// Learns a single word, adding its frequencies to the frequency table.
	/// </summary>
	public void Learn(IList<T> word)
	{
		Learn((IReadOnlyList<T>)new ReadOnlyCollection<T>(word));
	}

	/// <summary>
	/// Returns the next value to add to the specified word-in-progress.
	/// </summary>
	/// <param name="wordSoFar">The word as generated so far.</param>
	/// <param name="rand">An implementation of Rand used to determine the next value.</param>
	public T GetNextValue(IReadOnlyList<T> wordSoFar, Rand rand)
	{
		if (wordSoFar == null)
		{
			throw new ArgumentNullException("wordSoFar");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		SubChain prev = new SubChain(wordSoFar, wordSoFar.Count - Order, Order);
		Dictionary<T, int> dict = _frequencies[prev];
		int total = dict.Values.Sum();
		foreach (var (value, count) in dict)
		{
			int r = rand.Int32(0, total - 1);
			if (r < count)
			{
				return value;
			}
			total -= count;
		}
		throw new Exception("Internal error.");
	}

	/// <summary>
	/// Returns the next value to add to the specified word-in-progress.
	/// </summary>
	/// <param name="wordSoFar">The word as generated so far.</param>
	/// <param name="rand">An implementation of Rand used to determine the next value.</param>
	public T GetNextValue(IList<T> wordSoFar, Rand rand)
	{
		return GetNextValue((IReadOnlyList<T>)new ReadOnlyCollection<T>(wordSoFar), rand);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Order", Order);
		writer.WriteToPath("Frequencies", _frequencies);
	}

	/// <summary>
	/// Adds one frequency occurence for the specified value following the specified sub-chain.
	/// </summary>
	private void AddOneCount(SubChain prev, T next)
	{
		if (!_frequencies.TryGetValue(prev, out Dictionary<T, int> dict))
		{
			_frequencies.Add(prev, dict = new Dictionary<T, int>());
		}
		if (dict.TryGetValue(next, out var count))
		{
			dict[next] = count + 1;
		}
		else
		{
			dict[next] = 1;
		}
	}
}
