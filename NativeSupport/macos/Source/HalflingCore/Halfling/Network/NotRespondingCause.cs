namespace Halfling.Network;

/// <summary>
/// Specifies why a Connection is not responding.
/// </summary>
public enum NotRespondingCause
{
	/// <summary>
	/// The connection was not closed due to non-responsiveness.
	/// </summary>
	None,
	/// <summary>
	/// The connection became non-responsive because it didn't receive an expected earlier reliable message.
	/// </summary>
	WaitingForEarlierMessage,
	/// <summary>
	/// The connection became non-responsive because it didn't receive a ping return message.
	/// </summary>
	WaitingForPingReturn,
	/// <summary>
	/// The connection became non-responsive because it didn't receive a reliable message ack.
	/// </summary>
	WaitingForAck,
	/// <summary>
	/// The connection became non-responsive because messages were neither sent nor received in a while.
	/// </summary>
	NoActivity
}
