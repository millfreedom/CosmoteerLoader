using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Removes a control group from a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RemoveShipGroup")]
internal class MPRemoveShipGroupInput : MPInput
{
	/// <summary>
	/// Gets the ship whose control groups are being changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the control group being removed from the ship.
	/// </summary>
	[Serialize]
	public int Group { get; private set; }

	/// <summary>
	/// Required for deserialization.
	/// </summary>
	protected MPRemoveShipGroupInput()
	{
	}

	/// <summary>
	/// Creates a new MPRemoveShipGroupInput.
	/// </summary>
	public MPRemoveShipGroupInput(Ship ship, int group)
	{
		Ship = ship;
		Group = group;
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
		if (Ship != null)
		{
			MetadataPlayerKey playerKey = game.Mode.GetMetadataPlayerKey(playerID);
			if (Ship.Metadata.ControlGroupsByPlayer.TryGetValue(playerKey, out HashSet<int> controlGroups))
			{
				controlGroups.Remove(Group);
			}
		}
	}
}
