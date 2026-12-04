using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the ship cull lock for the sending player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCullLock")]
internal class MPSetCullLockInput : MPInput
{
	/// <summary>
	/// Gets the ship that should be cull locked, or null to not have a ship cull locked.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Creates a new MPSetCullLockInput.
	/// </summary>
	public MPSetCullLockInput(Ship? ship)
	{
		Ship = ship;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		game.Sim.Mode.CullLocks[playerID] = Ship;
	}
}
