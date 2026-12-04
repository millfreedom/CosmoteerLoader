using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Sets the ship construction cost mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetConstructionMode")]
internal class MPSetConstructionModeInput : MPInput
{
	[Serialize]
	public ConstructionMode ConstructionMode { get; private set; }

	/// <summary>
	/// Creates a new MPSetConstructionModeInput.
	/// </summary>
	public MPSetConstructionModeInput(ConstructionMode constructionMode)
	{
		ConstructionMode = constructionMode;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		((CreativeGameModeManager)game.Mode).ConstructionMode = ConstructionMode;
		if (ConstructionMode == ConstructionMode.CrewResources)
		{
			return;
		}
		foreach (Ship ship in game.Sim.Ships)
		{
			ship.OptionalConstructionManager?.CancelAll();
		}
	}
}
