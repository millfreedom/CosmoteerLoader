using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Halfling.Collections;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the parts that belong to a control group of a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetPartGroup")]
internal class MPSetPartGroupInput : MPInput
{
	/// <summary>
	/// Gets the ship whose part control group is being set.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the control group being set.
	/// </summary>
	[Serialize]
	public int Group { get; private set; }

	/// <summary>
	/// Gets a modifiable collection of parts that should belong to the control group.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<PartSaveData> Parts { get; } = new List<PartSaveData>();

	/// <summary>
	/// Required for deserialization.
	/// </summary>
	protected MPSetPartGroupInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetPartGroupInput.
	/// </summary>
	public MPSetPartGroupInput(Ship ship, int group, IEnumerable<PartSaveData>? parts = null)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		Group = group;
		if (parts != null)
		{
			Parts.AddRange(parts);
		}
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Execute(game, game.LocalPlayerIndex, game.NetManager.LocalPlayerID);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && (Ship.Commands.IsCommandableBy(playerIndex) | force))
		{
			if (!Ship.Metadata.PartControlGroups.TryGetValue(Group, out HashSet<PartSaveData> groupParts))
			{
				Ship.Metadata.PartControlGroups.Add(Group, groupParts = new HashSet<PartSaveData>());
			}
			groupParts.Clear();
			groupParts.AddRange(Parts);
		}
	}
}
