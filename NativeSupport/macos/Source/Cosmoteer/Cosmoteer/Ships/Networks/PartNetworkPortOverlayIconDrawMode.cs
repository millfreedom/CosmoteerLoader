namespace Cosmoteer.Ships.Networks;

public enum PartNetworkPortOverlayIconDrawMode
{
	Never,
	/// <summary>
	/// Only draw the port icon if the port is on a primary (currently being placed) part.
	/// </summary>
	Primary,
	/// <summary>
	/// Only draw the port icon if the port is currently able to connect to a primary port.
	/// </summary>
	CanConnect,
	Always
}
