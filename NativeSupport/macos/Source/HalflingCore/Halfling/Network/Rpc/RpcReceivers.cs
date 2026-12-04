using System;
using System.IO;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectBits;

namespace Halfling.Network.Rpc;

/// <summary>
/// Stores data describing which messenger(s) will receive a remote procedure call.
/// </summary>
public readonly struct RpcReceivers : IEquatable<RpcReceivers>, IGenericSerializable, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// Specifies which messenger(s) will receive a remote procedure call.
	/// </summary>
	public enum RpcMode : byte
	{
		/// <summary>
		/// The call will be received by the server and all of its connections, including the sender.
		/// </summary>
		All,
		/// <summary>
		/// The call will be received by the server, unless it is a specified messenger, and all of its connections,
		/// including the sender but except for a specified messenger.
		/// </summary>
		AllExcept,
		/// <summary>
		/// The call will be received by the server, unless it is the sender, and all of its connections, except for the sender.
		/// </summary>
		Others,
		/// <summary>
		/// The call will be received by the server, unless it is the sender or a specified messenger,
		/// and all of its connections, except for the sender and a specified messenger.
		/// </summary>
		OthersExcept,
		/// <summary>
		/// The call will be received by the server only, even if it is the sender.
		/// </summary>
		Server,
		/// <summary>
		/// The call won't be received by the server, but it will be received by all of its connections, including the sender.
		/// </summary>
		Clients,
		/// <summary>
		/// The call won't be received by the server, but it will be received by all of its connections, including the
		/// sender but except for a specified messenger.
		/// </summary>
		ClientsExcept,
		/// <summary>
		/// The call won't be received by the server, but it will be received by all of its connections, except for the sender.
		/// </summary>
		OtherClients,
		/// <summary>
		/// The call won't be received by the server, but it will be received by all of its connections,
		/// except for the sender and a specified messenger.
		/// </summary>
		OtherClientsExcept,
		/// <summary>
		/// The call will be received by the owner only, even if it is the sender.
		/// If the owner is not set, then the owner is assumed to be the server.
		/// </summary>
		Owner,
		/// <summary>
		/// The call won't be received by the owner, but it will be received by all of its slaves, including the sender.
		/// If the owner is not set, then the owner is assumed to be the server.
		/// </summary>
		Slaves,
		/// <summary>
		/// The call won't be received by the owner, but it will be received by all of its slaves, including the
		/// sender by except for a specified messenger.
		/// If the owner is not set, then the owner is assumed to be the server.
		/// </summary>
		SlavesExcept,
		/// <summary>
		/// The call won't be received by the owner, but it will be received by all of its slaves, except for the sender.
		/// If the owner is not set, then the owner is assumed to be the server.
		/// </summary>
		OtherSlaves,
		/// <summary>
		/// The call won't be received by the owner, but it will be received by all of its slaves, except for the
		/// sender and a specified messenger.
		/// If the owner is not set, then the owner is assumed to be the server.
		/// </summary>
		OtherSlavesExcept,
		/// <summary>
		/// The call will only be received by the sender.
		/// </summary>
		Self,
		/// <summary>
		/// The call will be received by a single specified messenger.
		/// </summary>
		Single
	}

	/// <summary>
	/// The call will be received by the server and all of its connections, including the sender.
	/// This is the default, and is identical to calling "new RpcReceivers()".
	/// </summary>
	public static readonly RpcReceivers All = new RpcReceivers(RpcMode.All);

	/// <summary>
	/// The call will be received by the server, unless it is the sender, and all of its connections, except for the sender.
	/// </summary>
	public static readonly RpcReceivers Others = new RpcReceivers(RpcMode.Others);

	/// <summary>
	/// The call will be received by the server only, even if it is the sender.
	/// </summary>
	public static readonly RpcReceivers Server = new RpcReceivers(RpcMode.Server);

	/// <summary>
	/// The call won't be received by the server, but it will be received by all of its connections, including the sender.
	/// </summary>
	public static readonly RpcReceivers Clients = new RpcReceivers(RpcMode.Clients);

	/// <summary>
	/// The call won't be received by the server, but it will be received by all of its connections, except for the sender.
	/// </summary>
	public static readonly RpcReceivers OtherClients = new RpcReceivers(RpcMode.OtherClients);

	/// <summary>
	/// The call will be received by the owner only, even if it is the sender.
	/// If the owner is not set, then the owner is assumed to be the server.
	/// </summary>
	public static readonly RpcReceivers Owner = new RpcReceivers(RpcMode.Owner);

	/// <summary>
	/// The call won't be received by the owner, but it will be received by all of its slaves, including the sender.
	/// If the owner is not set, then the owner is assumed to be the server.
	/// </summary>
	public static readonly RpcReceivers Slaves = new RpcReceivers(RpcMode.Slaves);

	/// <summary>
	/// The call won't be received by the owner, but it will be received by all of its slaves, except for the sender.
	/// If the owner is not set, then the owner is assumed to be the server.
	/// </summary>
	public static readonly RpcReceivers OtherSlaves = new RpcReceivers(RpcMode.OtherSlaves);

	/// <summary>
	/// The call will only be received by the sender.
	/// </summary>
	public static readonly RpcReceivers Self = new RpcReceivers(RpcMode.Self);

	/// <summary>
	/// Which messenger(s) will receive a remote procedure call.
	/// </summary>
	public readonly RpcMode Mode;

	/// <summary>
	/// Depending on the Mode field, this may be either the single receiving messenger or an excepted messenger.
	/// </summary>
	public readonly MessengerID MessengerID;

	/// <summary>
	/// The call will be received by the single specified messenger.
	/// </summary>
	public static RpcReceivers Single(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.Single, messengerID);
	}

	/// <summary>
	/// The call will be received by the server, unless it is the specified messenger, and all of its connections,
	/// including the sender but except for the specified messenger.
	/// </summary>
	public static RpcReceivers AllExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.AllExcept, messengerID);
	}

	/// <summary>
	/// The call will be received by the server, unless it is the sender or the specified messenger,
	/// and all of its connections, except for the sender and the specified messenger.
	/// </summary>
	public static RpcReceivers OthersExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.OthersExcept, messengerID);
	}

	/// <summary>
	/// The call won't be received by the server, but it will be received by all of its connections, including the
	/// sender but except for the specified messenger.
	/// </summary>
	public static RpcReceivers ClientsExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.ClientsExcept, messengerID);
	}

	/// <summary>
	/// The call won't be received by the server, but it will be received by all of its connections,
	/// except for the sender and the specified messenger.
	/// </summary>
	public static RpcReceivers OtherClientsExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.OtherClientsExcept, messengerID);
	}

	/// <summary>
	/// The call won't be received by the owner, but it will be received by all of its slaves, including the
	/// owner by except for the specified messenger.
	/// If the owner is not set, then the owner is assumed to be the server.
	/// </summary>
	public static RpcReceivers SlavesExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.SlavesExcept, messengerID);
	}

	/// <summary>
	/// The call won't be received by the owner, but it will be recieved by all of its slaves,
	///  except for the sender and the specified messenger.
	/// </summary>
	public static RpcReceivers OtherSlavesExcept(MessengerID messengerID)
	{
		return new RpcReceivers(RpcMode.OtherSlavesExcept, messengerID);
	}

	/// <summary>
	/// Initializes a new RpcReceivers object.
	/// </summary>
	private RpcReceivers(RpcMode mode, MessengerID messengerId = default(MessengerID))
	{
		Mode = mode;
		MessengerID = messengerId;
	}

	/// <summary>
	/// Reads a new RpcReceivers object from the specified BinaryReader.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	public RpcReceivers(BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Mode = (RpcMode)reader.ReadByte();
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			MessengerID = reader.ReadMessengerID();
			break;
		default:
			MessengerID = MessengerID.Zero;
			break;
		}
	}

	/// <summary>
	/// Reads a new RpcReceivers object from the specified BinaryReader.
	/// </summary>
	/// <param name="customFlags">The 4 high-order unused bits that were read but ignored and so may be used to store custom information.</param>
	public RpcReceivers(BinaryReader reader, out byte customFlags)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		byte b = reader.ReadByte();
		Mode = (RpcMode)(b & 0xF);
		customFlags = (byte)(b & 0xF0);
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			MessengerID = reader.ReadMessengerID();
			break;
		default:
			MessengerID = MessengerID.Zero;
			break;
		}
	}

	/// <summary>
	/// Reads a new RpcReceivers object from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private RpcReceivers(GenericSerialReader reader, MemberInfo member)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Mode = reader.ReadFromPath<RpcMode>("Mode", ReadFlags.None, null, member);
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			MessengerID = reader.ReadFromPath<MessengerID>("MessengerID");
			break;
		default:
			MessengerID = MessengerID.Zero;
			break;
		}
	}

	/// <summary>
	/// Returns whether this RpcReceivers object is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is RpcReceivers rr)
		{
			return Equals(rr);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this RpcReceivers object is equal to the specified RpcReceivers object.
	/// </summary>
	public bool Equals(RpcReceivers rpcReceivers)
	{
		if (Mode == rpcReceivers.Mode)
		{
			return MessengerID == rpcReceivers.MessengerID;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this RpcReceivers object.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Mode.GetHashCode();
		return hash * 23 + MessengerID.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this RpcReceivers object.
	/// </summary>
	public override string ToString()
	{
		return Mode switch
		{
			RpcMode.All => "{All}", 
			RpcMode.AllExcept => $"{{All Except: {MessengerID}}}", 
			RpcMode.Others => "{Others}", 
			RpcMode.OthersExcept => $"{{Others Except: {MessengerID}}}", 
			RpcMode.Server => "{Server}", 
			RpcMode.Clients => "{Clients}", 
			RpcMode.ClientsExcept => $"{{Clients Except: {MessengerID}}}", 
			RpcMode.OtherClients => "{Other Clients}", 
			RpcMode.OtherClientsExcept => $"{{Other Clients Except: {MessengerID}}}", 
			RpcMode.Owner => "{Owner}", 
			RpcMode.Slaves => "{Slaves}", 
			RpcMode.SlavesExcept => $"{{Slaves Except: {MessengerID}}}", 
			RpcMode.OtherSlaves => "{Other Slaves}", 
			RpcMode.OtherSlavesExcept => $"{{Other Slaves Except: {MessengerID}}}", 
			RpcMode.Self => "{Self}", 
			RpcMode.Single => $"{{Single Receiver: {MessengerID}}}", 
			_ => throw new NotSupportedException($"Unknown RpcMode '{Mode}'."), 
		};
	}

	/// <summary>
	/// Writes this RpcReceivers object to the specified BinaryWriter.
	/// </summary>
	public void WriteTo(BinaryWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write((byte)Mode);
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			writer.Write(MessengerID);
			break;
		}
	}

	/// <summary>
	/// Writes this RpcReceivers object to the specified BinaryWriter.
	/// </summary>
	/// <param name="customFlags">The 4 high-order bits that are unused by this RpcReceivers and so may store other information.</param>
	public void WriteTo(BinaryWriter writer, byte customFlags)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		customFlags &= 0xF0;
		writer.Write((byte)((uint)Mode | (uint)customFlags));
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			writer.Write(MessengerID);
			break;
		}
	}

	/// <summary>
	/// Writes this RpcReceivers object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Mode", (byte)Mode, WriteFlags.None, null, member);
		switch (Mode)
		{
		case RpcMode.AllExcept:
		case RpcMode.OthersExcept:
		case RpcMode.ClientsExcept:
		case RpcMode.OtherClientsExcept:
		case RpcMode.SlavesExcept:
		case RpcMode.OtherSlavesExcept:
		case RpcMode.Single:
			writer.WriteToPath("MessengerID", MessengerID);
			break;
		}
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write((byte)Mode);
		writer.Write(MessengerID);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write((byte)Mode);
		writer.Write(MessengerID);
	}

	/// <summary>
	/// Returns whether the specified RpcReceivers objects are equal.
	/// </summary>
	public static bool operator ==(RpcReceivers left, RpcReceivers right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified RpcReceivers objects are not equal.
	/// </summary>
	public static bool operator !=(RpcReceivers left, RpcReceivers right)
	{
		return !left.Equals(right);
	}
}
