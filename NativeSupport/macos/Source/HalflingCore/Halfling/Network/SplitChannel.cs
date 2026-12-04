namespace Halfling.Network;

/// <summary>
/// A sub-Channel created by a ChannelSplitter.
/// Contains a unique identifier that allows messages to be routed to the appropriate SplitChannel.
/// </summary>
public abstract class SplitChannel<TIdentifier> : ChannelBase
{
	/// <summary>
	/// The identifier unique to this SplitChannel that allows messages to be routed to the appropriate SplitChannel.
	/// </summary>
	public TIdentifier UniqueID { get; }

	/// <summary>
	/// Initializes a new SplitChannel.
	/// </summary>
	protected SplitChannel(TIdentifier id)
	{
		UniqueID = id;
	}
}
