namespace Cosmoteer.Multiplayer;

/// <summary>
/// Identifies why a player left the game.
/// </summary>
internal enum PlayerLeaveCause
{
	/// <summary>
	/// The player left the game deliberately.
	/// </summary>
	Left,
	/// <summary>
	/// The connection to the player was lost.
	/// </summary>
	Disconnected,
	/// <summary>
	/// The player was kicked by the host.
	/// </summary>
	Kicked
}
