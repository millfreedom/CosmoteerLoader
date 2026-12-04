using System;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Network;

/// <summary>
/// Wraps an owner Messenger identification number along with a unique object index.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct NetObjectID : IEquatable<NetObjectID>, IComparable<NetObjectID>
{
	/// <summary>
	/// An NetObjectID whose OwnerID is 0 and ObjectIndex is 0, signifying that no object is being identified.
	/// </summary>
	public static readonly NetObjectID None;

	/// <summary>
	/// The identifier of the Messenger that owns the object.
	/// </summary>
	[Serialize]
	[PortableHash]
	public MessengerID OwnerID;

	/// <summary>
	/// The index of the particular object unique within its owner.
	/// </summary>
	[Serialize]
	[PortableHash]
	public int ObjectIndex;

	/// <summary>
	/// Initializes a new NetObjectID with the specified owner ID and object index.
	/// </summary>
	/// <param name="ownerID">The identifier of the Messenger that owns the object.</param>
	/// <param name="objectIndex">The index of the particular object unique within its owner.</param>
	public NetObjectID(MessengerID ownerID, int objectIndex)
	{
		OwnerID = ownerID;
		ObjectIndex = objectIndex;
	}

	/// <summary>
	/// Deconstructs this NetObjectID into its constituent owner ID and object index.
	/// </summary>
	public readonly void Deconstruct(out MessengerID ownerID, out int objectIndex)
	{
		ownerID = OwnerID;
		objectIndex = ObjectIndex;
	}

	/// <summary>
	/// Returns whether this NetObjectID is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is NetObjectID oid)
		{
			return Equals(oid);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this NetObjectID is equal to the specified NetObjectID.
	/// </summary>
	public readonly bool Equals(NetObjectID oid)
	{
		if (OwnerID == oid.OwnerID)
		{
			return ObjectIndex == oid.ObjectIndex;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this NetObjectID.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + OwnerID.GetHashCode();
		return hash * 23 + ObjectIndex.GetHashCode();
	}

	/// <summary>
	/// Compares this NetObjectID with the specified NetObjectID.
	/// </summary>
	public readonly int CompareTo(NetObjectID oid)
	{
		int ret = OwnerID.CompareTo(oid.OwnerID);
		if (ret == 0)
		{
			return ObjectIndex.CompareTo(oid.ObjectIndex);
		}
		return ret;
	}

	/// <summary>
	/// Returns the string representation of this NetObjectID.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{OwnerID={OwnerID}, ObjectIndex={ObjectIndex}}}";
	}

	/// <summary>
	/// Returns whether the specified ObjectIDs are equal.
	/// </summary>
	public static bool operator ==(NetObjectID oid1, NetObjectID oid2)
	{
		return oid1.Equals(oid2);
	}

	/// <summary>
	/// Returns whether the specified ObjectIDs are not equal.
	/// </summary>
	public static bool operator !=(NetObjectID oid1, NetObjectID oid2)
	{
		return !oid1.Equals(oid2);
	}
}
