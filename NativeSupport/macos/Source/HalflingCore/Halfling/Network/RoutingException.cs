using System;

namespace Halfling.Network;

/// <summary>
/// An exception thrown when a message could not be routed to the appropriate SpitChannel.
/// </summary>
public class RoutingException<TIdentifier> : Exception
{
	/// <summary>
	/// Gets the ID of the channel that failed routing.
	/// </summary>
	public TIdentifier ChannelID { get; }

	/// <summary>
	/// Creates a new RoutingException.
	/// </summary>
	public RoutingException(TIdentifier channelID)
		: base($"Could not route message to sub-Channel {channelID} because that channel does not exist.")
	{
		ChannelID = channelID;
	}
}
