using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cosmoteer.Game.Multiplayer;
using Halfling.Logging;
using Halfling.PortableHashing;
using Halfling.PortableHashing.DefaultHashers;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Data;

/// <summary>
/// Efficiently stores and compares string identifiers as a single integer.
/// </summary>
/// <typeparam name="T">The type of object being identified. Essentially a namespace for the IDs.</typeparam>
internal readonly struct ID<T> : IEquatable<ID<T>>, IComparable<ID<T>>, IGenericSerializable, IPortableHashable
{
	private static readonly Lock s_lockObj = new Lock();

	private static readonly Dictionary<string, int> s_namesToIndices = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);

	private static readonly Dictionary<int, string> s_indicesToNames = new Dictionary<int, string>();

	private static readonly Dictionary<int, int> s_integrityHashes = new Dictionary<int, int>();

	private static readonly StringHasher s_hasher = new StringHasher();

	private readonly int _index;

	/// <summary>
	/// Gets the total number of IDs of type T.
	/// </summary>
	public static int Count => s_namesToIndices.Count;

	/// <summary>
	/// Initializes an ID with the specified underlying index.
	/// </summary>
	private ID(int index)
	{
		_index = index;
	}

	/// <summary>
	/// Initializes an ID of the specified name.
	/// </summary>
	public ID(string name)
	{
		_index = GetIndex(name);
	}

	/// <summary>
	/// Initializes an ID by reading its name from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private ID(GenericSerialReader reader)
	{
		string name = reader.Read<string>();
		_index = GetIndex(name);
	}

	/// <summary>
	/// Returns whether this ID is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is ID<T> id)
		{
			return Equals(id);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ID is equal to the specified other ID.
	/// </summary>
	public bool Equals(ID<T> other)
	{
		return _index == other._index;
	}

	/// <summary>
	/// Returns the hash code for this ID.
	/// </summary>
	public override int GetHashCode()
	{
		return _index;
	}

	/// <summary>
	/// Compares this ID to the specified other ID.
	/// </summary>
	public int CompareTo(ID<T> other)
	{
		if (_index == other._index)
		{
			return 0;
		}
		return string.CompareOrdinal(GetName(_index), GetName(other._index));
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(GetName(_index));
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		return hasher.GetPortableHash(GetName(_index).ToLowerInvariant());
	}

	/// <summary>
	/// Returns the string representation for this ID.
	/// </summary>
	public override string ToString()
	{
		return GetName(_index);
	}

	/// <summary>
	/// Generates the integrity hash for this ID.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		int hash;
		lock (s_integrityHashes)
		{
			if (!s_integrityHashes.TryGetValue(_index, out hash))
			{
				hash = s_hasher.GetPortableHash(null, GetName(_index), null);
				s_integrityHashes.Add(_index, hash);
			}
		}
		hash.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether the specified IDs are equal.
	/// </summary>
	public static bool operator ==(ID<T> left, ID<T> right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified IDs are not equal.
	/// </summary>
	public static bool operator !=(ID<T> left, ID<T> right)
	{
		return !left.Equals(right);
	}

	/// <summary>
	/// Explicitly converts an ID to its underlying index.
	/// </summary>
	public static explicit operator int(ID<T> id)
	{
		return id._index;
	}

	/// <summary>
	/// Explicitly creates an ID from its underlying index.
	/// </summary>
	public static explicit operator ID<T>(int index)
	{
		return new ID<T>(index);
	}

	/// <summary>
	/// Returns the index for the specified ID name, allocating the index if necessary.
	/// </summary>
	private static int GetIndex(string name)
	{
		if (name.Length == 0)
		{
			return 0;
		}
		using (s_lockObj.EnterScope())
		{
			if (!s_namesToIndices.TryGetValue(name, out var index))
			{
				index = s_namesToIndices.Count + 1;
				s_namesToIndices.Add(name, index);
				s_indicesToNames.Add(index, name);
			}
			return index;
		}
	}

	/// <summary>
	/// Returns the name that corresponds with the specified index.
	/// </summary>
	private static string GetName(int index)
	{
		if (index == 0)
		{
			return string.Empty;
		}
		using (s_lockObj.EnterScope())
		{
			try
			{
				return s_indicesToNames[index];
			}
			catch
			{
				Logger.Log("Type: " + typeof(T));
				Logger.Log("Index: " + index);
				throw;
			}
		}
	}
}
