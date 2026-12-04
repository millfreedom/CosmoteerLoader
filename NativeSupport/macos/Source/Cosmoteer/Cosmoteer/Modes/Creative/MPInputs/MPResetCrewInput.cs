using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Resets all crew back to their initial stations.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResetCrew")]
internal class MPResetCrewInput : MPInput
{
	/// <summary>
	/// Gets a modifiable collection of the ships whose crew should be reset.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Creates a new MPResetCrewInput.
	/// </summary>
	public MPResetCrewInput()
	{
	}

	/// <summary>
	/// Creates a new MPResetCrewInput.
	/// </summary>
	public MPResetCrewInput(IEnumerable<Ship> ships)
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
		foreach (Ship ship in Ships)
		{
			if (ship == null)
			{
				continue;
			}
			foreach (CrewSoul c in ship.Crew.Assigned)
			{
				if (c.CrewSource == null)
				{
					c.RefreshSource(allowNoPath: true);
				}
				c.ResetToSource();
			}
			ship.InitializeToMax(fillResources: false);
		}
	}
}
