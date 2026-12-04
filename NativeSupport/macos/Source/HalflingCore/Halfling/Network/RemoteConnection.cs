using System.Net;
using Halfling.Timing;

namespace Halfling.Network;

/// <summary>
/// The local interface to a remote NetworkMessenger on the network.
/// </summary>
public abstract class RemoteConnection : Connection
{
	/// <summary>
	/// Gets the NetworkMessenger on the local side of this Connection.
	/// </summary>
	public new NetworkMessenger LocalMessenger { get; }

	/// <summary>
	/// Returns the target IP end point of this Connection.
	/// </summary>
	public abstract EndPoint TargetEndPoint { get; }

	/// <summary>
	/// Gets the current rolling-average round-trip time it takes for a message to be sent to and then back from the connected NetworkMessenger.
	/// </summary>
	public abstract Time Latency { get; }

	/// <summary>
	/// Gets the current rolling-average number of bytes sent per second through this RemoteConnection.
	/// </summary>
	public abstract long CurrentBytesSentPerSecond { get; }

	/// <summary>
	/// Gets the current rolling-average number of bytes received per second through this RemoteConnection.
	/// </summary>
	public abstract long CurrentBytesReceivedPerSecond { get; }

	/// <summary>
	/// Gets the average number of bytes sent per second over the lifetime of this NetworkMessenger.
	/// </summary>
	public abstract long AverageBytesSentPerSecond { get; }

	/// <summary>
	/// Gets the average number of bytes received per second over the lifetime of this NetworkMessenger.
	/// </summary>
	public abstract long AverageBytesReceivedPerSecond { get; }

	/// <summary>
	/// Gets the total number of bytes sent through this RemoteConnection.
	/// </summary>
	public abstract long TotalBytesSent { get; }

	/// <summary>
	/// Gets the total number of bytes received through this RemoteConnection.
	/// </summary>
	public abstract long TotalBytesReceived { get; }

	/// <summary>
	/// Gets the current fraction of unreliable messages sent through this RemoteConnection that have been lost.
	/// </summary>
	public abstract float CurrentUnreliableMessageLossRate { get; }

	/// <summary>
	/// Gets the average fraction of unreliable messages sent through this RemoteConnection that have been lost over its lifetime.
	/// </summary>
	public abstract float AverageUnreliableMessageLossRate { get; }

	/// <summary>
	/// Initializes a new RemoteConnection.
	/// </summary>
	protected RemoteConnection(MessengerID id, NetworkMessenger localMessenger)
		: base(id, localMessenger)
	{
		LocalMessenger = localMessenger;
	}

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		return base.GetDebugText() + " (Latency: " + Latency.ToString(".000") + " sec)";
	}
}
