using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// A message that is sent when one player sends a text chat message to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ChatMessage
{
	[Serialize]
	public string PlayerName;

	[Serialize]
	public string Text;

	[Serialize]
	public int? Team;

	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public string? UniquePlayerKey;

	public ChatMessage(string playerName, string text, int? team = null, string? uniquePlayerKey = null)
	{
		PlayerName = playerName;
		UniquePlayerKey = uniquePlayerKey;
		Text = text;
		Team = team;
	}

	[GenericConstructor]
	public ChatMessage(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		PlayerName = TextUtils.SanitizePlayerName(PlayerName);
		Text = TextUtils.SanitizeChatText(Text);
	}
}
