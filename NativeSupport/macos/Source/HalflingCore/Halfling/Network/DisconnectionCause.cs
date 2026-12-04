namespace Halfling.Network;

/// <summary>
/// Specifies why a Connection was closed.
/// </summary>
public enum DisconnectionCause
{
	/// <summary>
	/// The Connection was deliberately closed by the local Messenger.
	/// </summary>
	DeliberateLocal,
	/// <summary>
	/// The Connection was deliberately closed by the remote Messenger.
	/// </summary>
	DeliberateRemote,
	/// <summary>
	/// The Connection was closed because the connection to it was inadvertently lost.
	/// </summary>
	NotResponding,
	/// <summary>
	/// The Connection was removed from the ConnectionSet but not actually closed.
	/// </summary>
	RemovedFromSet
}
