using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Stores information about a specified ship belonging to a specific player in a multiplayer game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MPShipInit
{
	[Serialize]
	public readonly byte[] ShipData;

	[Serialize]
	public readonly byte[] IconData;

	[Serialize]
	public readonly string ShipName;

	[Serialize]
	public readonly int ShipCost;

	public MPShipInit(byte[] shipData, byte[] iconData, string shipName, int shipCost)
	{
		ShipData = shipData;
		IconData = iconData;
		ShipName = shipName;
		ShipCost = shipCost;
	}
}
