namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Specifies the type of signal to other players.
/// </summary>
internal enum MPSignals
{
	JumpingReadyToJump,
	JumpingRemoveShips,
	JumpingFreezeSim,
	JumpingSwitchSim,
	JumpingClearDestination
}
