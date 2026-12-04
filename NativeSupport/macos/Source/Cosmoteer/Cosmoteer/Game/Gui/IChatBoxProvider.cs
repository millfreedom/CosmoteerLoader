using Cosmoteer.Gui.Multiplayer;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Exposes a <see cref="T:Cosmoteer.Game.Gui.GameChatBox" /> instance.
/// </summary>
internal interface IChatBoxProvider
{
	/// <summary>
	/// Gets the chat box.
	/// </summary>
	ChatBox ChatBox { get; }
}
