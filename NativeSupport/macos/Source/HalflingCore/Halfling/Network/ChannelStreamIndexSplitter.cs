using System;
using System.IO;

namespace Halfling.Network;

/// <summary>
/// Splits a single Channel into multiple sub-Channels, each using a different stream index.
/// </summary>
public class ChannelStreamIndexSplitter : ChannelSplitter<byte>
{
	private byte _nextChannelID;

	/// <summary>
	/// Creates a new ChannelStreamIndexSplitter that routes messages to and from the specified base Channel.
	/// </summary>
	/// <param name="baseChannel">The base Channel from and to which messages are routed.</param>
	/// <param name="initialChannels">
	/// The number of initial sub-Channels to create.
	/// </param>
	public ChannelStreamIndexSplitter(IChannel baseChannel, int initialChannels = 0)
		: base(baseChannel, initialChannels)
	{
	}

	/// <summary>
	/// Returns a fresh, possibly-unused channel identifier.
	/// </summary>
	protected override byte GetNextChannelID()
	{
		return _nextChannelID++;
	}

	/// <summary>
	/// Reads an identifier from the specified BinaryReader.
	/// </summary>
	protected override byte ReadIdentifier(BinaryReader reader, Message msg)
	{
		return msg.StreamIndex;
	}

	/// <summary>
	/// Writes the specified identifier to the specified BinaryWriter.
	/// </summary>
	protected override void WriteIdentifier(BinaryWriter writer, byte id, ref byte streamIndex)
	{
		if (streamIndex != 0)
		{
			throw new ArgumentException("Cannot send a message through a ChannelStreamIndexSplitter using a stream index other than 0.", "streamIndex");
		}
		streamIndex = id;
	}

	/// <summary>
	/// Returns the size in bytes of the identifier.
	/// </summary>
	protected override int GetIdentifierSize()
	{
		return 0;
	}
}
