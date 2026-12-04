using System;
using System.IO;
using Halfling;
using Halfling.Events;
using Halfling.Network;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Implements the IChatProvider interface using a single network channel.
/// </summary>
internal class ChannelChatProvider : IChatProvider
{
	private readonly IChannel _channel;

	private readonly TransmitMode _transmitMode;

	private readonly bool _isServer;

	/// <summary>
	/// Gets whether chat messages can currently be sent.
	/// </summary>
	public bool CanSendChat => _channel.IsOpen;

	/// <summary>
	/// Invoked when a chat message is received from another player.
	/// </summary>
	public event Action<ChatMessage>? ChatReceived;

	/// <summary>
	/// Creates a new ChannelChatProvider.
	/// </summary>
	public ChannelChatProvider(IChannel channel, TransmitMode transmitMode, bool isServer)
	{
		if (channel == null)
		{
			throw new ArgumentNullException("channel");
		}
		_channel = channel;
		_transmitMode = transmitMode;
		_isServer = isServer;
		WeakEventHandler.Subscribe<IChannel, MessageReceivedEventArgs>(channel, "MessageReceived", OnMessageReceived);
	}

	/// <summary>
	/// Sends the specified chat message to the other players.
	/// </summary>
	public void SendChat(ChatMessage msg)
	{
		using MessageData data = MessageData.Alloc();
		App.BinarySerializer.Write(data.GetWriter(), msg);
		_channel.SendMessage(data, _transmitMode, 0);
		if (_isServer)
		{
			ChatReceived?.Invoke(msg);
		}
	}

	/// <summary>
	/// Called when a message is received via the channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		BinaryReader reader = e.Message.Data.GetReader();
		ChatMessage msg = App.BinarySerializer.Read<ChatMessage>(reader);
		if (_isServer)
		{
			msg.UniquePlayerKey = e.Message.SenderEP?.GetUniquePlayerKey();
			using MessageData data = MessageData.Alloc();
			App.BinarySerializer.Write(data.GetWriter(), msg);
			ChatReceived?.Invoke(msg);
			_channel.SendMessage(data, _transmitMode, 0);
			return;
		}
		if (msg.UniquePlayerKey == null)
		{
			msg.UniquePlayerKey = e.Message.SenderEP?.GetUniquePlayerKey();
		}
		ChatReceived?.Invoke(msg);
	}
}
