using System;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets a ship's name, author, and description.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetShipInfo")]
internal class MPSetShipInfoInput : MPInput
{
	/// <summary>
	/// Gets the ship whose info is being edited.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the new name of the ship.
	/// </summary>
	[Serialize]
	public string ShipName { get; private set; }

	/// <summary>
	/// Gets the new author of the ship.
	/// </summary>
	[Serialize]
	public string Author { get; private set; }

	/// <summary>
	/// Gets the new description of the ship.
	/// </summary>
	[Serialize]
	public string Description { get; private set; }

	/// <summary>
	/// Creates a new MPSetShipInfoInput.
	/// </summary>
	public MPSetShipInfoInput(Ship ship, string shipName, string author, string description)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (shipName == null)
		{
			throw new ArgumentNullException("shipName");
		}
		if (author == null)
		{
			throw new ArgumentNullException("author");
		}
		if (description == null)
		{
			throw new ArgumentNullException("description");
		}
		Ship = ship;
		ShipName = shipName;
		Author = author;
		Description = description;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null)
		{
			Ship.Metadata.PlainShipName = TextUtils.SanitizeShipName(ShipName);
			Ship.Metadata.Author = Author;
			Ship.Metadata.Description = Description;
		}
	}
}
