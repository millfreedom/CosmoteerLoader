namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// Specifies who can adjust the speed of a multiplayer game.
/// </summary>
internal enum GameSpeedControl
{
	/// <summary>
	/// Game speed controls have been disabled.
	/// </summary>
	Disabled,
	/// <summary>
	/// Only the host can adjust the game speed.
	/// </summary>
	HostOnly,
	/// <summary>
	/// All players can adjust the game speed.
	/// </summary>
	Everyone
}
