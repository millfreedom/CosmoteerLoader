using System.Net;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Stores information about a player in the lobby.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class LobbyPlayerInfo
{
	public EndPoint? PlayerEP;

	[Serialize]
	public string PlayerName;

	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public string? GameName;

	public LobbyPlayerInfo(EndPoint? playerEP, string playerName, string? gameName)
	{
		PlayerEP = playerEP;
		PlayerName = playerName;
		GameName = gameName;
	}

	[GenericConstructor]
	public LobbyPlayerInfo(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		PlayerName = TextUtils.SanitizePlayerName(PlayerName);
		GameName = ((GameName != null) ? TextUtils.SanitizeMPGameName(GameName) : null);
	}

	/// <summary>
	/// Creates a LobbyPlayerInfo for the local player.
	/// </summary>
	public static LobbyPlayerInfo CreateLocal(string? gameName = null)
	{
		return new LobbyPlayerInfo(null, GameApp.Instance.GetLocalPlayerName(), (gameName != null) ? TextUtils.SanitizeMPGameName(gameName) : null);
	}
}
