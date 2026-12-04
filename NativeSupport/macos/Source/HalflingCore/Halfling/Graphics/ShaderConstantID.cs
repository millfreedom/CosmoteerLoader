using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Halfling.Graphics;

/// <summary>
/// Identifies a particular shader constant. Using ShaderConstantID is much faster than using string.
/// </summary>
public readonly struct ShaderConstantID : IEquatable<ShaderConstantID>, IComparable<ShaderConstantID>
{
	/// <summary>
	/// Efficiently implements the IComparer interface for comparing ShaderConstantIDs.
	/// </summary>
	private class ShaderConstantIDComparer : IEqualityComparer<ShaderConstantID>, IComparer<ShaderConstantID>
	{
		public static readonly ShaderConstantIDComparer Instance = new ShaderConstantIDComparer();

		public bool Equals(ShaderConstantID x, ShaderConstantID y)
		{
			return x._id == y._id;
		}

		public int GetHashCode(ShaderConstantID obj)
		{
			return (int)obj._id;
		}

		public int Compare(ShaderConstantID x, ShaderConstantID y)
		{
			return (int)(x._id - y._id);
		}
	}

	private static readonly Lock s_lockObj = new Lock();

	private static readonly ConcurrentDictionary<(string Name, ShaderConstantType Type), uint> s_idsByName = new ConcurrentDictionary<(string, ShaderConstantType), uint>();

	private static readonly ConcurrentDictionary<(uint ID, ShaderConstantType Type), string> s_namesByID = new ConcurrentDictionary<(uint, ShaderConstantType), string>();

	private static readonly Dictionary<ShaderConstantType, uint> s_nextIDs = new Dictionary<ShaderConstantType, uint>();

	private readonly uint _id;

	/// <summary>
	/// A very fast IEqualityComparer that can be used to compare ShaderConstantIDs.
	/// </summary>
	public static IEqualityComparer<ShaderConstantID> EqualityComparer => ShaderConstantIDComparer.Instance;

	/// <summary>
	/// A very fast IComparer that can be used to compare ShaderConstantIDs.
	/// </summary>
	public static IComparer<ShaderConstantID> Comparer => ShaderConstantIDComparer.Instance;

	/// <summary>
	/// Creates a new ShaderConstantID whose underlying ID is the specified integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ShaderConstantID(uint id)
	{
		_id = id;
	}

	/// <summary>
	/// Returns the name of shader constant of the specified type to which this ShaderConstantID refers.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public string GetConstantName(ShaderConstantType constantType)
	{
		return s_namesByID[(_id, constantType)];
	}

	/// <summary>
	/// Returns whether this ShaderConstantID is equal to the specified other ShaderConstantID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(ShaderConstantID other)
	{
		return _id == other._id;
	}

	/// <summary>
	/// Returns whether this ShaderConstantID is equal to the specified object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override bool Equals(object? obj)
	{
		if (obj is ShaderConstantID scid)
		{
			return Equals(scid);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this ShaderConstantID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		return (int)_id;
	}

	/// <summary>
	/// Compares this ShaderConstantID to the specified other ShaderConstantID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int CompareTo(ShaderConstantID other)
	{
		return (int)(_id - other._id);
	}

	/// <summary>
	/// Returns the string representation of this ShaderConstantID.
	/// This is the string representation of the underlying ID number, *not* the name of the constant.
	/// Use the GetConstantName() method to get the name of the referred constant.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override string ToString()
	{
		return _id.ToString();
	}

	/// <summary>
	/// Returns the ShaderConstantID that represents a constant of the specified name and type.
	/// </summary>
	public static ShaderConstantID Lookup(string constantName, ShaderConstantType constantType)
	{
		if (constantName == null)
		{
			throw new ArgumentNullException("constantName");
		}
		if (!s_idsByName.TryGetValue((constantName, constantType), out var id))
		{
			throw new KeyNotFoundException($"No loaded shader has a constant named '{constantName}' of type '{constantType}'.");
		}
		return new ShaderConstantID(id);
	}

	/// <summary>
	/// Attempts to retrieve the ShaderConstantID that represents a constant of the specified name and type.
	/// Returns false if no such constant has been allocated.
	/// </summary>
	public static bool TryLookup(string constantName, ShaderConstantType constantType, out ShaderConstantID constantID)
	{
		if (constantName == null)
		{
			throw new ArgumentNullException("constantName");
		}
		if (s_idsByName.TryGetValue((constantName, constantType), out var id))
		{
			constantID = new ShaderConstantID(id);
			return true;
		}
		constantID = default;
		return false;
	}

	/// <summary>
	/// Allocates and returns a new ShaderConstantID for a constant with the specified name and type.
	/// If there is already an existing ID for the name/type pair, the existing ID will be returned.
	/// </summary>
	public static ShaderConstantID Allocate(string constantName, ShaderConstantType constantType)
	{
		using (s_lockObj.EnterScope())
		{
			if (!s_idsByName.TryGetValue((constantName, constantType), out var id))
			{
				if (!s_nextIDs.TryGetValue(constantType, out id))
				{
					id = 0u;
				}
				s_nextIDs[constantType] = id + 1;
				if (!s_idsByName.TryAdd((constantName, constantType), id))
				{
					throw new Exception("Internal error.");
				}
				if (!s_namesByID.TryAdd((id, constantType), constantName))
				{
					throw new Exception("Internal error.");
				}
			}
			return new ShaderConstantID(id);
		}
	}

	/// <summary>
	/// Returns whether the specified ShaderConstantIDs are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(ShaderConstantID scid1, ShaderConstantID scid2)
	{
		return scid1._id == scid2._id;
	}

	/// <summary>
	/// Returns whether the specified ShaderConstantIDs are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(ShaderConstantID scid1, ShaderConstantID scid2)
	{
		return scid1._id != scid2._id;
	}

	/// <summary>
	/// Implicitly converts the specified ShaderConstantID to its underlying integer ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator uint(ShaderConstantID scid)
	{
		return scid._id;
	}
}
