using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Sets friendly fire on or off.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetFriendlyFire")]
internal class MPSetFriendlyFireInput : MPInput
{
	[Serialize]
	public bool FriendlyFire { get; private set; }

	/// <summary>
	/// Creates a new MPSetFriendlyFireInput.
	/// </summary>
	public MPSetFriendlyFireInput(bool friendlyFire)
	{
		FriendlyFire = friendlyFire;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		((CreativeGameModeManager)game.Mode).FriendlyFire = FriendlyFire;
	}
}
