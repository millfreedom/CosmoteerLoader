using Cosmoteer.Multiplayer;
using Halfling.Gui.Components.DataBinding;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Implements LobbyScreen for the local area network.
/// </summary>
internal class LanLobbyScreen : LobbyScreen
{
	/// <summary>
	/// Creates the LanLobbyScreen.
	/// </summary>
	public LanLobbyScreen(MenuBackground background, ListDataSource<ChatRecord>? chatMessages = null)
		: base(background)
	{
		OnConnected(new BroadcastLobbyProvider(GameApp.Messenger.Broadcaster), chatMessages);
	}
}
