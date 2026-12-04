using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores data about a ship that the player can choose to start the game with.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StarterShipRules
{
	[Serialize]
	public ShipFile Ship;

	[Serialize]
	public KeyString DescriptionKey;
}
