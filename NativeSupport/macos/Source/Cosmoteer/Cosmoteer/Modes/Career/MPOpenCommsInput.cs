using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Opens a communications channel between two ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "OpenComms")]
internal class MPOpenCommsInput : MPInput
{
	/// <summary>
	/// Gets the caller ship.
	/// </summary>
	[Serialize]
	public Ship? Caller { get; private set; }

	/// <summary>
	/// Gets the callee ship.
	/// </summary>
	[Serialize]
	public Ship? Callee { get; private set; }

	/// <summary>
	/// Creates a new MPOpenCommsInput.
	/// </summary>
	public MPOpenCommsInput(Ship caller, Ship callee)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		Caller = caller;
		Callee = callee;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Caller == null || Callee == null)
		{
			return;
		}
		CareerSimModeManager mode = (CareerSimModeManager)game.Sim.Mode;
		if (Callee.ExistsInSim(game.Sim) && mode.CanShipCallShip(Caller, Callee) && mode.WillShipAnswerCall(Caller, Callee))
		{
			if (!mode.OpenComms.TryGetValue(Callee, out HashSet<Ship> callers))
			{
				mode.OpenComms.Add(Callee, callers = new HashSet<Ship>());
			}
			callers.Add(Caller);
		}
	}
}
