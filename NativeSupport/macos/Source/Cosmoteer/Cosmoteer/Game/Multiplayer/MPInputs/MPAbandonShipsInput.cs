using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Causes crew to abandon their ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AbandonShips")]
internal class MPAbandonShipsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of ships to abandon.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Ships.Count == 0;

	/// <summary>
	/// Creates a new MPAbandonShipsInput.
	/// </summary>
	public MPAbandonShipsInput()
	{
	}

	/// <summary>
	/// Creates a new MPAbandonShipsInput that self-destructs the specified ship.
	/// </summary>
	public MPAbandonShipsInput(Ship ship)
	{
		Ships.Add(ship);
	}

	/// <summary>
	/// Creates a new MPAbandonShipsInput that self-destructs the specified ships.
	/// </summary>
	public MPAbandonShipsInput(IEnumerable<Ship> ships)
	{
		Ships.AddRange(ships);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ships.Count == 0)
		{
			throw new Exception("Expected at least one ship.");
		}
		for (int i = 0; i < Ships.Count; i++)
		{
			Ship ship = Ships[i];
			if (ship == null || (!force && (!ship.Commands.IsCommandableBy(playerIndex) || !ship.ExistsInSim(game.Sim))))
			{
				continue;
			}
			using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc(ship.Crew.Assigned);
			foreach (CrewSoul c in crew)
			{
				ship.Crew.UnassignCrew(c, killed: false);
			}
			ship.Resources.ClearAllManualTransferJobs();
			ship.Resources.ClearAllSalvageJobs();
			ship.Metadata.PlayerIndex = -3;
		}
	}
}
