using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Clears all of the destroyed parts, doors, and crew of the specified ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ClearDestroyed")]
internal class MPClearDestroyedInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of ships whose destroyed parts should be cleared.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Ships.Count == 0;

	/// <summary>
	/// Creates a new MPClearDestroyedInput.
	/// </summary>
	public MPClearDestroyedInput()
	{
	}

	/// <summary>
	/// Creates a new MPClearDestroyedInput that clears the destroyed parts of the specified ship.
	/// </summary>
	public MPClearDestroyedInput(Ship ship)
	{
		Ships.Add(ship);
	}

	/// <summary>
	/// Creates a new MPClearDestroyedInput that clears the destroyed parts of the specified ships.
	/// </summary>
	public MPClearDestroyedInput(IEnumerable<Ship> ships)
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
		for (int i = 0; i < Ships.Count; i++)
		{
			Ship s = Ships[i];
			if (s != null && (force || (s.Commands.IsCommandableBy(playerIndex) && s.ExistsInSim(game.Sim))))
			{
				s.DestroyedDoors.Clear();
				s.DestroyedParts.Clear();
				if (game.Sim.Mode.RepairHiresCrew(s))
				{
					s.Crew.KilledCrew = 0;
				}
				s.BuildHistory.Clear();
			}
		}
	}
}
