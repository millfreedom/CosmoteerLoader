using System;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Clears all queued constructions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ClearConstructions")]
internal class MPClearConstructionsInput : MPInput
{
	/// <summary>
	/// Gets the ship whose constructions should be cleared.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets whether the ship's blueprints should be reverted to match its physical state.
	/// </summary>
	[Serialize]
	public bool RevertBlueprints { get; private set; }

	/// <summary>
	/// Creates a new MPClearConstructionsInput that cancels all constructions on the specified ship.
	/// </summary>
	public MPClearConstructionsInput(Ship ship, bool revertBlueprints)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		RevertBlueprints = revertBlueprints;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && Ship.ExistsInSim(game.Sim, falseIfNoParts: false) && Ship.Commands.IsCommandableBy(playerIndex))
		{
			Ship.OptionalConstructionManager?.CancelAll(cancelPrePurchased: true, RevertBlueprints);
		}
	}
}
