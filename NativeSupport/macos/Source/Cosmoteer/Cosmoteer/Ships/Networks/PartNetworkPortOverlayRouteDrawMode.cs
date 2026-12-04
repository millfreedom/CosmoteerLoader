namespace Cosmoteer.Ships.Networks;

public enum PartNetworkPortOverlayRouteDrawMode
{
	Never,
	/// <summary>
	/// Only draw the route line if the port is connected to another port.
	/// </summary>
	Connected,
	Always
}
