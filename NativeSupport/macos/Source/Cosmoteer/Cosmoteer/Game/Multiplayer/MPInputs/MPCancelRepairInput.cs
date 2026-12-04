using System;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Cancels a queued repair.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CancelRepair")]
internal class MPCancelRepairInput : MPInput
{
	/// <summary>
	/// Gets the part whose queued repair should be canceled.
	/// </summary>
	[Serialize]
	public Part? Part { get; private set; }

	/// <summary>
	/// Creates a new MPCancelRepairInput that cancels repairing the specified part.
	/// </summary>
	public MPCancelRepairInput(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Part = part;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Part?.Ship != null && Part.ExistsInSim(game.Sim) && Part.Ship.Commands.IsCommandableBy(playerIndex))
		{
			ConstructionManager cm = Part.Ship.OptionalConstructionManager;
			if (cm != null && cm.IsRepairQueued(Part))
			{
				cm.CancelRepairPart(Part);
			}
		}
	}
}
