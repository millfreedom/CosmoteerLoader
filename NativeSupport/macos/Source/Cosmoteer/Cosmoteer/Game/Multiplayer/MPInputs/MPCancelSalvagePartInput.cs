using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Cancels an instruction to salvage a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CancelSalvagePart")]
internal class MPCancelSalvagePartInput : MPInput
{
	/// <summary>
	/// Gets the ship doing the salvaging.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the part being salvaged.
	/// </summary>
	[Serialize]
	public Part? SalvagePart { get; private set; }

	/// <summary>
	/// Creates a new MPCancelSalvagePartInput that cancels any job of the specified ship to salvage the specified part.
	/// </summary>
	public MPCancelSalvagePartInput(Ship ship, Part salvagePart)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		Ship = ship;
		SalvagePart = salvagePart;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Ship.Resources.GetSalvageJob(SalvagePart, MPValueType.Displayed)?.Cancel(confirmed: false);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && Ship.ExistsInSim(game.Sim) && Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) && SalvagePart != null)
		{
			Ship.Resources.GetSalvageJob(SalvagePart, MPValueType.Confirmed)?.Cancel(confirmed: true);
		}
	}
}
