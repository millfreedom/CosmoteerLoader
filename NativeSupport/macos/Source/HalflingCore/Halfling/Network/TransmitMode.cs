namespace Halfling.Network;

/// <summary>
/// Specifies how messages are transmitted.
/// </summary>
public enum TransmitMode
{
	/// <summary>
	/// Messages are guaranteed to arrive and in order.
	/// </summary>
	Reliable,
	/// <summary>
	/// Messages are not guaranteed to arrive, but those that do will arrive in order.
	/// </summary>
	Unreliable,
	/// <summary>
	/// Messages are not guaranteed to arrive or arrive in any order relative to other messages, and may even be duplicated.
	/// </summary>
	UnreliableUnordered
}
