using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Stores information about a public game lobby.
/// </summary>
public record PublicLobbyInfo(CSteamID LobbyID, string LobbyName, int CurMembers, int MaxMembers);
