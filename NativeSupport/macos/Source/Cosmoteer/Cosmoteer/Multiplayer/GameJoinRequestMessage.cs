using System.Collections.Generic;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// A request from a client to join a game hosted on another computer.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class GameJoinRequestMessage
{
	[Serialize]
	public string PlayerName;

	[Serialize]
	public string GameVersion;

	[Serialize]
	public int RulesHash;

	[Serialize]
	public HashSet<ModData> Mods;

	[Serialize]
	public string Password;

	public GameJoinRequestMessage(string playerName, string? password)
	{
		PlayerName = playerName;
		GameVersion = Versions.MPGameVersion;
		RulesHash = GameApp.Rules.RulesHash;
		Mods = new HashSet<ModData>(GameApp.Assets.LoadedGameplayMods);
		Password = password ?? "";
	}

	[GenericConstructor]
	public GameJoinRequestMessage(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		PlayerName = TextUtils.SanitizePlayerName(PlayerName);
	}
}
