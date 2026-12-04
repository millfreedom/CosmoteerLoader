namespace Halfling.Network;

/// <summary>
/// Identifies the state of a NetworkMessenger.
/// </summary>
public enum NetworkMessengerState
{
	/// <summary>
	/// Networking has not been initialized.
	/// </summary>
	NotInitialized,
	/// <summary>
	/// Networking is in the process of being initialized.
	/// </summary>
	Initializing,
	/// <summary>
	/// Networking has been initialized and is ready to be used.
	/// </summary>
	Initialized,
	/// <summary>
	/// Networking is in the process of being shut down.
	/// </summary>
	ShuttingDown
}
