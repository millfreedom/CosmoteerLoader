using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets whether a specific resource type is banned for collection on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetResourceBanned")]
internal class MPSetResourceBannedInput : MPInput
{
	/// <summary>
	/// Gets the ship whose resource type ban is being set.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the resource type being banned or unbanned.
	/// </summary>
	[Serialize]
	public ID<ResourceRules> ResourceType { get; private set; }

	/// <summary>
	/// Gets whether the resource type should be banned or not.
	/// </summary>
	[Serialize]
	public bool Banned { get; private set; }

	/// <summary>
	/// Required for deserialization.
	/// </summary>
	protected MPSetResourceBannedInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetResourceBannedInput.
	/// </summary>
	public MPSetResourceBannedInput(Ship ship, ID<ResourceRules> resourceType, bool banned)
	{
		Ship = ship;
		ResourceType = resourceType;
		Banned = banned;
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
		if (Ship == null || !(Ship.Commands.IsCommandableBy(playerIndex) | force))
		{
			return;
		}
		if (Banned)
		{
			ShipMetadata metadata = Ship.Metadata;
			if (metadata.BannedResourceTypes == null)
			{
				HashSet<ID<ResourceRules>> hashSet = (metadata.BannedResourceTypes = new HashSet<ID<ResourceRules>>());
			}
			Ship.Metadata.BannedResourceTypes.Add(ResourceType);
		}
		else if (Ship.Metadata.BannedResourceTypes != null)
		{
			Ship.Metadata.BannedResourceTypes.Remove(ResourceType);
			if (Ship.Metadata.BannedResourceTypes.Count == 0)
			{
				Ship.Metadata.BannedResourceTypes = null;
			}
		}
	}
}
