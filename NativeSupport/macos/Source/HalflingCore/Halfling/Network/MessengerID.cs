using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectBits;

namespace Halfling.Network;

/// <summary>
/// Uniquely identifies a Messenger or NetworkMessenger.
/// </summary>
public readonly struct MessengerID : IEquatable<MessengerID>, IComparable<MessengerID>, IGenericSerializable, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// A MessengerID that is equivalent to 0.
	/// </summary>
	public static readonly MessengerID Zero = new MessengerID(0uL);

	/// <summary>
	/// The length of the MessengerID in bytes.
	/// </summary>
	public const int ByteLength = 8;

	private readonly ulong _id;

	/// <summary>
	/// Initializes a new MessengerID with the specified underlying ulong value.
	/// </summary>
	private MessengerID(ulong id)
	{
		_id = id;
	}

	/// <summary>
	/// Reads a new MessengerID from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private MessengerID(GenericSerialReader reader, MemberInfo member)
	{
		string str = reader.Read<string>(ReadFlags.None, null, member);
		this = Parse(str);
	}

	/// <summary>
	/// Reads a new MessengerID from the specified BinaryReader.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	private MessengerID(BinaryReader reader)
	{
		_id = reader.ReadUInt64();
	}

	/// <summary>
	/// Generates a new random MessengerID.
	/// </summary>
	public static MessengerID NewRandom()
	{
		ulong value;
		do
		{
			value = CryptoRand.Instance.UInt64();
		}
		while (value == 0L);
		return new MessengerID(value);
	}

	/// <summary>
	/// Parses a MessengerID from the specified string.
	/// </summary>
	public static MessengerID Parse(string str)
	{
		return new MessengerID(ulong.Parse(str, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
	}

	/// <summary>
	/// Attempts to parse a MessengerID from the specified string.
	/// </summary>
	public static bool TryParse(string str, out MessengerID id)
	{
		if (ulong.TryParse(str, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var num))
		{
			id = new MessengerID(num);
			return true;
		}
		id = default;
		return false;
	}

	/// <summary>
	/// Returns whether this MessengerID is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is MessengerID id)
		{
			return Equals(id);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this MessengerID is equal to the specified other MessengerID.
	/// </summary>
	public bool Equals(MessengerID other)
	{
		return _id == other._id;
	}

	/// <summary>
	/// Returns the hash code for this MessengerID.
	/// </summary>
	public override int GetHashCode()
	{
		return _id.GetHashCode();
	}

	/// <summary>
	/// Compares this MessengerID to the specified other MessengerID.
	/// </summary>
	public int CompareTo(MessengerID other)
	{
		return _id.CompareTo(other._id);
	}

	/// <summary>
	/// Returns the string representation of this MessengerID.
	/// </summary>
	public override string ToString()
	{
		return _id.ToString("X16");
	}

	/// <summary>
	/// Writes this MessengerID to the specified GenericSerialWriter.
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
		dest.Write(_id);
	}

	/// <summary>
	/// Writes this object to the specified destination object.
	/// </summary>
	void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode dest, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = dest.GetDataWriter();
		writer.Write(_id);
	}

	/// <summary>
	/// Returns whether the specified MessengerID values are equal.
	/// </summary>
	public static bool operator ==(MessengerID left, MessengerID right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified MessengerID values are not equal.
	/// </summary>
	public static bool operator !=(MessengerID left, MessengerID right)
	{
		return !left.Equals(right);
	}

	/// <summary>
	/// Explicitly converts a MessengerID to an unsigned long.
	/// </summary>
	public static explicit operator ulong(MessengerID mid)
	{
		return mid._id;
	}

	/// <summary>
	/// Explicitly converts an unsigned long to a MessengerID.
	/// </summary>
	public static explicit operator MessengerID(ulong value)
	{
		return new MessengerID(value);
	}
}
