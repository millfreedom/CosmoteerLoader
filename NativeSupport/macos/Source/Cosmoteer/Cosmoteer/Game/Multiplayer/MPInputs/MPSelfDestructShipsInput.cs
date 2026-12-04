using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Causes ships to self-destruct.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SelfDestructShips")]
internal class MPSelfDestructShipsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of ships to self-destruct.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Gets or sets the duration of the self-destruct.
	/// </summary>
	[Serialize]
	public Time Duration { get; set; } = 5f;

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Ships.Count == 0;

	/// <summary>
	/// Creates a new MPSelfDestructShipsInput.
	/// </summary>
	public MPSelfDestructShipsInput()
	{
	}

	/// <summary>
	/// Creates a new MPSelfDestructShipsInput that self-destructs the specified ship.
	/// </summary>
	public MPSelfDestructShipsInput(Ship ship)
	{
		Ships.Add(ship);
	}

	/// <summary>
	/// Creates a new MPSelfDestructShipsInput that self-destructs the specified ships.
	/// </summary>
	public MPSelfDestructShipsInput(IEnumerable<Ship> ships)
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
			Ship s = Ships[i];
			if (s != null && (force || ((game.Sim.Mode.AllowUnlimitedSelfDestruct() ? s.Commands.IsCommandableBy(playerIndex) : s.Commands.CanExecuteCommandsFrom(playerIndex)) && s.ExistsInSim(game.Sim))))
			{
				s.SelfDestruct(Duration, forceAllParts: false);
			}
		}
	}
}
