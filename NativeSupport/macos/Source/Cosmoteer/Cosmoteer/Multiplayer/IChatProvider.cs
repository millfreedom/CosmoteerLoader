using System;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Provides the underlying ability to send and receive chat messages.
/// </summary>
internal interface IChatProvider
{
	/// <summary>
	/// Gets whether chat messages can currently be sent.
	/// </summary>
	bool CanSendChat { get; }

	/// <summary>
	/// Invoked when a chat message is received from another player.
	/// </summary>
	event Action<ChatMessage> ChatReceived;

	/// <summary>
	/// Sends the specified chat message to the other players.
	/// </summary>
	void SendChat(ChatMessage msg);
}
