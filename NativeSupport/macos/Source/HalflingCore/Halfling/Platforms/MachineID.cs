using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectBits;

namespace Halfling.Platforms;

/// <summary>
/// Identifies a computer machine uniquely within the world.
/// </summary>
public readonly struct MachineID : IEquatable<MachineID>, IComparable<MachineID>, IGenericSerializable, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>
{
	/// <summary>
	/// A MachineID that is equivalent to 0.
	/// </summary>
	public static readonly MachineID Zero = new MachineID(0uL, 0uL);

	private readonly ulong _id1;

	private readonly ulong _id2;

	/// <summary>
	/// Initializes a new MachineID with the specified underlying ulong values.
	/// </summary>
	public MachineID(ulong id1, ulong id2)
	{
		_id1 = id1;
		_id2 = id2;
	}

	/// <summary>
	/// Reads a new MachineID from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private MachineID(GenericSerialReader reader, MemberInfo member)
	{
		string str = reader.Read<string>(ReadFlags.None, null, member);
		this = Parse(str);
	}

	/// <summary>
	/// Reads a new MachineID from the specified BinaryReader.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	private MachineID(BinaryReader reader)
	{
		_id1 = reader.ReadUInt64();
		_id2 = reader.ReadUInt64();
	}

	/// <summary>
	/// Generates a new random MachineID.
	/// </summary>
	public static MachineID NewRandom()
	{
		ulong id1;
		ulong id2;
		do
		{
			id1 = CryptoRand.Instance.UInt64();
			id2 = CryptoRand.Instance.UInt64();
		}
		while (id1 == 0L && id2 == 0L);
		return new MachineID(id1, id2);
	}

	/// <summary>
	/// Parses a MachineID from the specified string.
	/// </summary>
	public static MachineID Parse(string str)
	{
		if (str.Length != 32)
		{
			throw new FormatException("Expected string to be exactly 32 characters.");
		}
		ulong id1 = ulong.Parse(str.Substring(0, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		ulong id2 = ulong.Parse(str.Substring(16, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		return new MachineID(id1, id2);
	}

	/// <summary>
	/// Attempts to parse a MachineID from the specified string.
	/// </summary>
	public static bool TryParse(string str, out MachineID id)
	{
		if (str.Length == 32 && ulong.TryParse(str.Substring(0, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id2) && ulong.TryParse(str.Substring(16, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id3))
		{
			id = new MachineID(id2, id3);
			return true;
		}
		id = default;
		return false;
	}

	/// <summary>
	/// Deconstructs this MachineID into its underlying values.
	/// </summary>
	public void Deconstruct(out ulong id1, out ulong id2)
	{
		id1 = _id1;
		id2 = _id2;
	}

	/// <summary>
	/// Returns whether this MachineID is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is MachineID uid)
		{
			return Equals(uid);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this MachineID is equal to the specified other MachineID.
	/// </summary>
	public bool Equals(MachineID other)
	{
		if (_id1 == other._id1)
		{
			return _id2 == other._id2;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this MachineID.
	/// </summary>
	public override int GetHashCode()
	{
		return (_id1.GetHashCode() * 397) ^ _id2.GetHashCode();
	}

	/// <summary>
	/// Compares this MachineID to the specified other MachineID.
	/// </summary>
	public int CompareTo(MachineID other)
	{
		int res = _id1.CompareTo(other._id1);
		if (res != 0)
		{
			return res;
		}
		return _id2.CompareTo(other._id2);
	}

	/// <summary>
	/// Returns the string representation of this MachineID.
	/// </summary>
	public override string ToString()
	{
		return _id1.ToString("X16") + _id2.ToString("X16");
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(ToString(), WriteFlags.None, null, member);
	}

	/// <summary>
	/// Writes this object to the specified destination object.
	/// </summary>
	void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter dest, ProgressTracker? progressTracker, MemberInfo? member)
	{
		dest.Write(_id1);
		dest.Write(_id2);
	}

	/// <summary>
	/// Returns whether the specified MachineID values are equal.
	/// </summary>
	public static bool operator ==(MachineID left, MachineID right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified MachineID values are not equal.
	/// </summary>
	public static bool operator !=(MachineID left, MachineID right)
	{
		return !left.Equals(right);
	}
}
