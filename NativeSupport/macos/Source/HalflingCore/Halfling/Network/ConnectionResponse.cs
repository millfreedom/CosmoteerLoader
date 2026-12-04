namespace Halfling.Network;

/// <summary>
/// Indicates the result of an attempt to connect to another NetworkMessenger.
/// </summary>
public enum ConnectionResponse
{
	/// <summary>
	/// The connection request was accepted by the remote NetworkMessenger.
	/// </summary>
	Accepted,
	/// <summary>
	/// The connection request was denied by the remote NetworkMessenger
	/// </summary>
	Denied,
	/// <summary>
	/// The remote NetworkMessenger could not be reached and the connection request timed out.
	/// </summary>
	TimedOut,
	/// <summary>
	/// The connection request was canceled by the local NetworkMessenger.
	/// </summary>
	Canceled
}
