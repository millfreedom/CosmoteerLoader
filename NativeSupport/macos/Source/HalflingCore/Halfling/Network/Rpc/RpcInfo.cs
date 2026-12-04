namespace Halfling.Network.Rpc;

/// <summary>
/// Contains metadata about a received remote procedure call.
/// </summary>
public class RpcInfo
{
	/// <summary>
	/// Gets the sending Messenger's globally-unique identifier.
	/// </summary>
	public MessengerID SenderID { get; }

	/// <summary>
	/// Gets how the message was transmitted.
	/// </summary>
	public TransmitMode Mode { get; }

	/// <summary>
	/// Creates a new RpcInfo.
	/// </summary>
	public RpcInfo(MessengerID senderID, TransmitMode mode)
	{
		SenderID = senderID;
		Mode = mode;
	}
}
