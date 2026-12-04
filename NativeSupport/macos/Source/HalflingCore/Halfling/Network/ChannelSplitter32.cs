using System.IO;

namespace Halfling.Network;

/// <summary>
/// Splits a single Channel into multiple sub-Channels, each identified by a 32-bit integer.
/// </summary>
public class ChannelSplitter32 : ChannelSplitter<int>
{
	private int _nextChannelID = int.MinValue;

	/// <summary>
	/// Creates a new ChannelIntSplitter that routes messages to and from the specified base Channel.
	/// </summary>
	/// <param name="baseChannel">The base Channel from and to which messages are routed.</param>
	/// <param name="initialChannels">
	/// The number of initial sub-Channels to create. The ID of the first SplitChannel will be int.MinValue,
	/// and the ID of each subsequent Channel will be one greater.
	/// </param>
	public ChannelSplitter32(IChannel baseChannel, int initialChannels = 0)
		: base(baseChannel, initialChannels)
	{
	}

	/// <summary>
	/// Returns a fresh, possibly-unused channel identifier.
	/// </summary>
	protected override int GetNextChannelID()
	{
		return _nextChannelID++;
	}

	/// <summary>
	/// Reads an identifier from the specified BinaryReader.
	/// </summary>
	protected override int ReadIdentifier(BinaryReader reader, Message msg)
	{
		return reader.ReadInt32();
	}

	/// <summary>
	/// Writes the specified identifier to the specified BinaryWriter.
	/// </summary>
	protected override void WriteIdentifier(BinaryWriter writer, int id, ref byte streamIndex)
	{
		writer.Write(id);
	}

	/// <summary>
	/// Returns the size in bytes of the identifier.
	/// </summary>
	protected override int GetIdentifierSize()
	{
		return 4;
	}
}
