using System;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Flags that specify which kind of updates the local player should receive from the lobby.
/// </summary>
[Flags]
public enum LobbySubscriptions
{
	None = 0,
	Games = 1,
	Players = 2,
	Chat = 4
}
