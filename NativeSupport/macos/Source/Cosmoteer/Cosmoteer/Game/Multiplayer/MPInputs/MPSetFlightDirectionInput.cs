using System;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the flight direction of a ship
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetFlightDirection")]
internal class MPSetFlightDirectionInput : MPInput
{
	/// <summary>
	/// Gets the ship whose flight direction will be changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the new flight direction to set for the ship.
	/// </summary>
	[Serialize]
	public ShipFlightDirection FlightDirection { get; private set; }

	/// <summary>
	/// Creates a new MPSetFlightDirectionInput that sets the specified ship's flight direction.
	/// </summary>
	public MPSetFlightDirectionInput(Ship ship, ShipFlightDirection flightDirection)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		FlightDirection = flightDirection;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Ship.ExistsInSim(game.Sim))
		{
			MPValue<ShipFlightDirection> flightDirection = Ship.Metadata.FlightDirection;
			flightDirection.Displayed = FlightDirection;
			Ship.Metadata.FlightDirection = flightDirection;
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && (force || (Ship.Commands.IsCommandableBy(playerIndex) && Ship.ExistsInSim(game.Sim, falseIfNoParts: false))))
		{
			Ship.Metadata.FlightDirection = new MPValue<ShipFlightDirection>(FlightDirection);
		}
	}
}
