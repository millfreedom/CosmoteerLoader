using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Sets whether resource nuggets are spawned when parts are destroyed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetDestructionDropsResources")]
internal class MPSetDestructionDropsResourcesInput : MPInput
{
	[Serialize]
	public bool DestructionDropsResources { get; private set; }

	/// <summary>
	/// Creates a new MPSetDestructionDropsResourcesInput.
	/// </summary>
	public MPSetDestructionDropsResourcesInput(bool destructionDropsResources)
	{
		DestructionDropsResources = destructionDropsResources;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		((CreativeGameModeManager)game.Mode).DestructionDropsResources = DestructionDropsResources;
	}
}
