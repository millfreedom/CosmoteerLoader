using System;
using System.IO;
using Cosmoteer.Game.Multiplayer;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// A value that uniquely identifies an object within a game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal readonly struct ObjectID : IEquatable<ObjectID>, IComparable<ObjectID>
{
	[Serialize(Alias = "")]
	private readonly uint _id;

	/// <summary>
	/// Creates a new ObjectID with the specified underlying integer ID.
	/// </summary>
	private ObjectID(uint id)
	{
		_id = id;
	}

	/// <summary>
	/// Writes this ObjectID to the specified BinaryWriter.
	/// </summary>
	public void WriteTo(BinaryWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_id);
	}

	/// <summary>
	/// Generates the integrity hash for this CommandID.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_id.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this ObjectID is equal to the specified other ObjectID.
	/// </summary>
	public bool Equals(ObjectID other)
	{
		return _id == other._id;
	}

	/// <summary>
	/// Returns whether this ObjectID is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is ObjectID other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this ObjectID.
	/// </summary>
	public override int GetHashCode()
	{
		return (int)_id;
	}

	/// <summary>
	/// Compares this ObjectID to the specified other ObjectID.
	/// </summary>
	public int CompareTo(ObjectID other)
	{
		return _id.CompareTo(other._id);
	}

	/// <summary>
	/// Returns the string representation of this ObjectID.
	/// </summary>
	public override string ToString()
	{
		return _id.ToString("X");
	}

	/// <summary>
	/// Reads an ObjectID from the specified BinaryReader.
	/// </summary>
	public static ObjectID ReadFrom(BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new ObjectID(reader.ReadUInt32());
	}

	/// <summary>
	/// Generates a new random ObjectID.
	/// </summary>
	public static ObjectID NewRandom(Rand rand)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		uint id;
		do
		{
			id = rand.UInt32();
		}
		while (id == 0);
		return new ObjectID(id);
	}

	/// <summary>
	/// Returns whether the specified ObjectID values are equal.
	/// </summary>
	public static bool operator ==(ObjectID left, ObjectID right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified ObjectID values are not equal.
	/// </summary>
	public static bool operator !=(ObjectID left, ObjectID right)
	{
		return !left.Equals(right);
	}

	/// <summary>
	/// Adds the specified value to the specified ObjectID.
	/// </summary>
	public static ObjectID operator +(ObjectID left, uint right)
	{
		return new ObjectID(left._id + right);
	}

	/// <summary>
	/// Adds the specified value to the specified ObjectID.
	/// </summary>
	public static ObjectID operator +(uint left, ObjectID right)
	{
		return new ObjectID(left + right._id);
	}

	/// <summary>
	/// Subtracts the specified value from the specified ObjectID.
	/// </summary>
	public static ObjectID operator -(ObjectID left, uint right)
	{
		return new ObjectID(left._id - right);
	}

	/// <summary>
	/// Increments the specified ObjectID by one.
	/// </summary>
	public static ObjectID operator ++(ObjectID id)
	{
		return new ObjectID(id._id + 1);
	}

	/// <summary>
	/// Decrements the specified ObjectID by one.
	/// </summary>
	public static ObjectID operator --(ObjectID id)
	{
		return new ObjectID(id._id - 1);
	}

	/// <summary>
	/// Returns whether the left ObjectID comes before the right ObjectID.
	/// </summary>
	public static bool operator <(ObjectID left, ObjectID right)
	{
		return left.CompareTo(right) < 0;
	}

	/// <summary>
	/// Returns whether the left ObjectID comes after the right ObjectID.
	/// </summary>
	public static bool operator >(ObjectID left, ObjectID right)
	{
		return left.CompareTo(right) > 0;
	}

	/// <summary>
	/// Returns whether the left ObjectID is equal to or comes before the right ObjectID.
	/// </summary>
	public static bool operator <=(ObjectID left, ObjectID right)
	{
		return left.CompareTo(right) <= 0;
	}

	/// <summary>
	/// Returns whether the left ObjectID is equal to or comes after the right ObjectID.
	/// </summary>
	public static bool operator >=(ObjectID left, ObjectID right)
	{
		return left.CompareTo(right) >= 0;
	}

	/// <summary>
	/// Explicitly casts an ObjectID to its underlying value.
	/// </summary>
	public static explicit operator uint(ObjectID id)
	{
		return id._id;
	}
}
