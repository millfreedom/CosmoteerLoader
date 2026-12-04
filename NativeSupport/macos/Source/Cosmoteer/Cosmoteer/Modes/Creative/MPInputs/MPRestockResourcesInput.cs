using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Restocks the resources of specified ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RestockResources")]
internal class MPRestockResourcesInput : MPInput
{
	/// <summary>
	/// Gets a modifiable collection of the ships whose resources should be restocked.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Creates a new MPRestockResourcesInput.
	/// </summary>
	public MPRestockResourcesInput()
	{
	}

	/// <summary>
	/// Creates a new MPRestockResourcesInput.
	/// </summary>
	public MPRestockResourcesInput(IEnumerable<Ship> ships)
	{
		Ships.AddRange(ships);
	}

	/// <summary>
	/// Creates a new MPRestockResourcesInput.
	/// </summary>
	public MPRestockResourcesInput(Ship ship)
	{
		Ships.Add(ship);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (!game.Sim.Mode.AllowFreeBuild)
		{
			return;
		}
		foreach (Ship ship2 in Ships)
		{
			ship2?.InitializeToMax(fillResources: true, teleportCrew: false);
		}
	}
}
