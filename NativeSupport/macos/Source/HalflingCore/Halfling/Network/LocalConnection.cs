namespace Halfling.Network;

/// <summary>
/// The local interface to another Messenger in the same application.
/// </summary>
public abstract class LocalConnection : Connection
{
	/// <summary>
	/// Gets the Messenger to which this LocalConnection is an interface to.
	/// </summary>
	public abstract Messenger TargetMessenger { get; }

	/// <summary>
	/// Initializes a new LocalConnection.
	/// </summary>
	protected LocalConnection(MessengerID id, Messenger localMessenger)
		: base(id, localMessenger)
	{
	}
}
