using System.IO;
using Halfling.Platforms;

namespace Halfling.Network;

/// <summary>
/// Contains network-related extension methods.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Writes a MessengerID to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, MessengerID messengerID)
	{
		writer.Write((ulong)messengerID);
	}

	/// <summary>
	/// Reads a MessengerID from this BinaryReader.
	/// </summary>
	public static MessengerID ReadMessengerID(this BinaryReader reader)
	{
		return (MessengerID)reader.ReadUInt64();
	}

	/// <summary>
	/// Writes a MachineID to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, MachineID machineID)
	{
		var (id1, id2) = machineID;
		writer.Write(id1);
		writer.Write(id2);
	}

	/// <summary>
	/// Reads a MachineID from this BinaryReader.
	/// </summary>
	public static MachineID ReadMachineID(this BinaryReader reader)
	{
		ulong id1 = reader.ReadUInt64();
		ulong id2 = reader.ReadUInt64();
		return new MachineID(id1, id2);
	}
}
