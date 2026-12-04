using System.Net;

namespace Halfling.Network;

/// <summary>
/// Exposes methods that allow data to be sent and received.
/// </summary>
public interface IVirtualSocket
{
	/// <summary>
	/// Gets the maximum size of a packet that can be sent.
	/// </summary>
	int MaxPacketSize { get; }

	/// <summary>
	/// Gets the EndPoint to which messages should be sent for broadcasting, or null if broadcasting isn't supported.
	/// </summary>
	EndPoint? BroadcastEndPoint { get; }

	/// <summary>
	/// Invoked when a packet is received.
	/// May be called on any thread.
	/// </summary>
	event PacketReceiveHandler PacketReceivedAsync;

	/// <summary>
	/// Sends a packet to the specified destination.
	/// </summary>
	/// <returns>Whether the packet was able to be sent.</returns>
	bool SendPacket(MessageData data, EndPoint destination);

	/// <summary>
	/// Closes this virtual socket.
	/// </summary>
	void Close();

	/// <summary>
	/// Returns human-readable diagnostic text describing the state of the underlying transport to the specified destination,
	/// or null if the transport has nothing to report. Used when logging lost connections.
	/// </summary>
	string? GetDiagnosticText(EndPoint destination)
	{
		return null;
	}
}
