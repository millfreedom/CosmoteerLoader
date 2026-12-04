using System.Collections.Generic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkPort<out TPart, TComponent, in TPort> : IPartComponent<TPart> where TComponent : IPartComponent<TPart> where TPort : IPartNetworkPort<TPart, TComponent, TPort>
{
	new IPartNetworkPortRules Rules { get; }

	/// <summary>
	/// Outputs the ship-relative rects that this port is considered to occupy, and the rects that this port should search for other port receiver areas within.
	/// </summary>
	IEnumerable<PortRectPair> GetPortRects();

	/// <summary>
	/// Returns whether the port is able to support a new connection.
	/// </summary>
	bool CanSupportNewConnection(bool blueprintPartsOnly);

	/// <summary>
	/// Returns whether the port 'agrees' to a connection with another port.
	/// </summary>
	bool ShouldConnect(IntRect receiverArea, TPort otherPort, IntRect otherReceiverArea);

	/// <summary>
	/// Connects this port to another port and its node. Called in tandem on <paramref name="otherPort" />.
	/// </summary>
	void Connect(TPort otherPort, IntRect receiverArea, IntRect otherReceiverArea);

	/// <summary>
	/// Handles a disconnection from a previously connected port.
	/// </summary>
	void OnDisconnect(TPort otherPort);

	/// <summary>
	/// Handles logic immediately before the port is deregistered from the network. 
	/// </summary>
	void OnDeregistering(Ship ship);
}
