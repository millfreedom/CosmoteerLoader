using System;
using System.Net;

namespace Halfling.Network;

/// <summary>
/// Stores data for an event about a particular IP endpoint.
/// </summary>
public class EndPointEventArgs : EventArgs
{
	/// <summary>
	/// Gets the IP end point of the Messenger that is the subject of the event.
	/// </summary>
	public EndPoint EndPoint { get; }

	/// <summary>
	/// Creates a new EndPointEventArgs.
	/// </summary>
	public EndPointEventArgs(EndPoint ep)
	{
		if (ep == null)
		{
			throw new ArgumentNullException("ep");
		}
		EndPoint = ep;
	}
}
