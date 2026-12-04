using System;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Implements <see cref="T:Cosmoteer.Multiplayer.IChatProvider" /> with no functionality.
/// </summary>
internal class NullChatProvider : IChatProvider
{
	public bool CanSendChat => false;

	public event Action<ChatMessage>? ChatReceived
	{
		add
		{
		}
		remove
		{
		}
	}

	public void SendChat(ChatMessage msg)
	{
		throw new NotSupportedException();
	}
}
