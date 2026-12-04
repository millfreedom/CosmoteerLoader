using System;
using System.Net;
using System.Threading.Tasks;
using Halfling.Gui.Components.DataBinding;
using Halfling.Timing;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Provides access to information about the game lobby and allows the local player's own info to be broadcast to the other players in the lobby.
/// </summary>
internal interface ILobbyProvider
{
	/// <summary>
	/// Gets whether this lobby provider is currently connected.
	/// </summary>
	bool IsConnected { get; }

	/// <summary>
	/// Gets whether this lobby provider is currently enabled and has its network channels registered.
	/// </summary>
	bool IsEnabled { get; }

	/// <summary>
	/// Gets the collection of games listed in the lobby.
	/// </summary>
	IDataSource<LobbyGameInfo> Games { get; }

	/// <summary>
	/// Gets the collection of players listed in the lobby, or null if the player list is not available.
	/// </summary>
	IDataSource<LobbyPlayerInfo>? Players { get; }

	/// <summary>
	/// Gets the IChatProvider object through which chat messages are sent and received, or null if chat is not available.
	/// </summary>
	IChatProvider? Chat { get; }

	/// <summary>
	/// Gets the name of the lobby, or null if the lobby has no name.
	/// </summary>
	string? LobbyName { get; }

	/// <summary>
	/// Gets the lobby type, or null if the lobby has no type.
	/// </summary>
	LobbyType? LobbyType { get; }

	/// <summary>
	/// Gets the cross-session key that uniquely identifies the local player, if available.
	/// </summary>
	string? LocalUniquePlayerKey { get; }

	/// <summary>
	/// Invoked when this lobby provider becomes disconnected.
	/// </summary>
	event EventHandler<EventArgs> Disconnected;

	/// <summary>
	/// Enables this lobby provider and sets the specified subscriptions and local player/game info.
	/// </summary>
	void Enable(LobbySubscriptions subscriptions = LobbySubscriptions.None, LobbyPlayerInfo? localPlayerInfo = null, LobbyGameInfo? localGameInfo = null);

	/// <summary>
	/// Disables this lobby provider and clears all subscriptions and local player/game info.
	/// </summary>
	/// <param name="clearEventSubscribers">If true, all event subscribers will also be unsubscribed.</param>
	void DisableAndClear(bool clearEventSubscribers);

	/// <summary>
	/// Should be called every frame to update the status of the lobby.
	/// Can only be called while enabled.
	/// </summary>
	void Update();

	/// <summary>
	/// Sets what kind of updates the local player should receive from the lobby.
	/// Can only be called while enabled.
	/// </summary>
	void SetSubscriptions(LobbySubscriptions subscriptions);

	/// <summary>
	/// Sets the local LobbyGameInfo broadcast by the local player, or null if the local player isn't hosting a game.
	/// Can only be called while enabled.
	/// </summary>
	void SetLocalLobbyGameInfo(LobbyGameInfo? gameInfo);

	/// <summary>
	/// Sets the local LobbyPlayerInfo broadcast by the local player, or null if hte local player shouldn't be listed in the lobby.
	/// Can only be called while enabled.
	/// </summary>
	void SetLocalLobbyPlayerInfo(LobbyPlayerInfo? playerInfo);

	/// <summary>
	/// Estimates the ping to the specified game host.
	/// </summary>
	async Task<Time?> EstimatePing(EndPoint endPoint)
	{
		Time totalLatency = Time.Zero;
		int totalPings = 0;
		for (int i = 0; i < 4; i++)
		{
			Time? latency = await GameApp.Messenger.Ping(endPoint);
			if (!latency.HasValue)
			{
				break;
			}
			totalLatency += latency.Value;
			totalPings++;
		}
		return (totalPings > 0) ? new Time?(totalLatency / totalPings) : ((Time?)null);
	}
}
