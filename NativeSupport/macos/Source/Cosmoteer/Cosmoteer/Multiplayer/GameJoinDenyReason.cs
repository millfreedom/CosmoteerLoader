namespace Cosmoteer.Multiplayer;

/// <summary>
/// Identifies the reason why a player was not able to join a game.
/// </summary>
internal enum GameJoinDenyReason : byte
{
	/// <summary>
	/// The host is not running a game.
	/// </summary>
	GameNotRunning,
	/// <summary>
	/// The client's game version does not match the host's version.
	/// </summary>
	VersionIncompatible,
	/// <summary>
	/// The client's game data does not match the host's game data.
	/// </summary>
	DataIncompatible,
	/// <summary>
	/// The client and host have different mods.
	/// </summary>
	ModsIncompatible,
	/// <summary>
	/// The game has been closed by the host.
	/// </summary>
	GameClosed,
	/// <summary>
	/// The host's game already has the maximum number of players.
	/// </summary>
	GameFull,
	/// <summary>
	/// The client entered the incorrect password.
	/// </summary>
	IncorrectPassword,
	/// <summary>
	/// The client has been banned by the host.
	/// </summary>
	Banned,
	/// <summary>
	/// The reason why the player can't join is unknown.
	/// </summary>
	Unknown,
	/// <summary>
	/// The player has tried to join with the incorrect password too many times.
	/// </summary>
	TooManyPasswordAttempts
}
