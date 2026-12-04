using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Random;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Performs the steps necessary to launch a multiplayer game.
/// </summary>
internal abstract class GameLaunchFlow : ZeroButtonDialog
{
	/// <summary>
	/// Implements GameLaunchFlow for the host.
	/// </summary>
	private class HostLaunchFlow : GameLaunchFlow
	{
		private readonly ILobbyProvider _lobbyProvider;

		private readonly HashSet<MessengerID> _clientsReady = new HashSet<MessengerID>();

		/// <summary>
		/// Gets whether the launch successfully finished.
		/// </summary>
		public bool FinishedLaunch { get; private set; }

		/// <summary>
		/// Creates a new HostLaunchFlow.
		/// </summary>
		public HostLaunchFlow(ConnectionSet<RemoteConnection> connections, ILobbyProvider lobbyProvider, IChannel rpcChannel, IChannel streamChannel, GameInit init, GameSetupScreen gameSetupScreen, bool recordInputs, bool enableDesyncDebugging)
			: base(connections, Strings.FormatText("GameLaunchFlow/HostSendingFmt", 0), rpcChannel, streamChannel, isHost: true)
		{
			_lobbyProvider = lobbyProvider;
			DoHostLaunchFlow(init, gameSetupScreen, recordInputs, enableDesyncDebugging);
		}

		/// <summary>
		/// Handles the host launch flow.
		/// </summary>
		private async void DoHostLaunchFlow(GameInit init, GameSetupScreen gameSetupScreen, bool recordInputs, bool enableDesyncDebugging)
		{
			Logger.Log($"Starting multiplayer game as host with {Enumerable.Count(init.MPPlayers, (MPPlayerInit p) => p.IsHuman)} total human players.");
			long totalLength;
			List<(ChannelStream Stream, RemoteConnection Connection, EventHandler<ConnectionClosedEventArgs<Connection>> OnClosed)> streams;
			using (MemoryStream ms = new MemoryStream())
			{
				BinaryWriter writer = new BinaryWriter(ms);
				App.BinarySerializer.Write(writer, init, typeof(GameInit));
				totalLength = ms.Length;
				_startDataStreamRpc(totalLength, RpcReceivers.Clients);
				streams = new List<(ChannelStream, RemoteConnection, EventHandler<ConnectionClosedEventArgs<Connection>>)>();
				foreach (RemoteConnection connection in _connections)
				{
					ChannelStream stream = new ChannelStream(_streamChannel, connection.TargetID, leaveOpen: true, 0);
					ms.Position = 0L;
					ms.CopyTo(stream);
					stream.Flush();
					EventHandler<ConnectionClosedEventArgs<Connection>> onClosed = null;
					onClosed = delegate
					{
						stream.Dispose();
						streams.Remove((stream, connection, onClosed));
					};
					connection.Closed += onClosed;
					streams.Add((stream, connection, onClosed));
				}
				long received;
				while ((received = _GetMinReceivedBytes()) < totalLength)
				{
					double perc = (double)received / (double)totalLength * 100.0;
					MessageLabel.Text = Strings.FormatText("GameLaunchFlow/HostSendingFmt", perc);
					await UntilUpdate();
				}
				foreach (var (stream2, connection2, onClosed2) in streams)
				{
					stream2.Dispose();
					connection2.Closed -= onClosed2;
				}
				MessageLabel.Text = Strings.GetText("GameLaunchFlow/HostInitializing");
				await Task.Run(() =>
				{
					_game = init.CreateGame((GameRoot g) => new MPTempSetupManager(g, isHost: true));
				});
				_game.SetMainThread(Thread.CurrentThread);
				MessageLabel.Text = Strings.GetText("GameLaunchFlow/HostWaiting");
				while (!_connections.All((RemoteConnection c) => _clientsReady.Contains(c.TargetID)))
				{
					await UntilUpdate();
				}
				ulong instanceID = CryptoRand.Instance.UInt64();
				Logger.Log("Multiplayer Instance ID: " + instanceID);
				MPNetworkSetupInfo setupInfo = new MPNetworkSetupInfo(instanceID, _connections, init.MPPlayers, init.HasTeams, enableDesyncDebugging);
				MessageLabel.Text = Strings.GetText("GameLaunchFlow/HostStarting");
				_startGameRpc(setupInfo, RpcReceivers.Clients);
				_game.NetManager = new MPHostManager(gameSetupScreen, _lobbyProvider, _game, _connections, setupInfo, isResync: false, recordInputs);
				_game.NetManager.OnGameCreated(init);
				FinishedLaunch = true;
				App.Director.TryPopState(this);
			}
			long _GetMinReceivedBytes()
			{
				if (streams.Count <= 0)
				{
					return totalLength;
				}
				return streams.Min(((ChannelStream Stream, RemoteConnection Connection, EventHandler<ConnectionClosedEventArgs<Connection>> OnClosed) s) => s.Stream.BytesSentConfirmed);
			}
		}

		/// <summary>
		/// Called by the clients to indicate that they are ready to begin the game.
		/// </summary>
		protected override void ClientReadyRpc(RpcInfo rpcInfo)
		{
			_clientsReady.Add(rpcInfo.SenderID);
		}
	}

	/// <summary>
	/// Implements GameLaunchFlow for the client.
	/// </summary>
	private class ClientLaunchFlow : GameLaunchFlow
	{
		private readonly GameSetupScreen _gameSetupScreen;

		private readonly bool _recordInputs;

		private ChannelStream? _stream;

		private long _totalExpectedBytes;

		private GameInit? _init;

		/// <summary>
		/// Gets whether the launch successfully finished.
		/// </summary>
		public bool FinishedLaunch { get; private set; }

		/// <summary>
		/// Creates a new ClientLaunchFlow.
		/// </summary>
		public ClientLaunchFlow(ConnectionSet<RemoteConnection> connections, IChannel rpcChannel, IChannel streamChannel, GameSetupScreen gameSetupScreen, bool recordInputs)
			: base(connections, Strings.FormatText("GameLaunchFlow/ClientReceivingFmt", 0), rpcChannel, streamChannel, isHost: false)
		{
			_gameSetupScreen = gameSetupScreen;
			_recordInputs = recordInputs;
		}

		/// <summary>
		/// Called by the host when the stream of initialization data is starting to be sent.
		/// </summary>
		protected override void StartDataStreamRpc(long totalBytes)
		{
			_totalExpectedBytes = totalBytes;
			_stream = new ChannelStream(_streamChannel, leaveOpen: true, 0);
			_streamChannel.MessageReceived += OnStreamMessageReceived;
			OnStreamMessageReceived(null, null);
		}

		/// <summary>
		/// Will be called when a message is received through the stream channel, *after* the message has been handled by the ChannelStream.
		/// </summary>
		private async void OnStreamMessageReceived(object? sender, MessageReceivedEventArgs? e)
		{
			if (_stream == null)
			{
				return;
			}
			long totalReceived = _stream.BytesReceived;
			if (totalReceived < _totalExpectedBytes)
			{
				double perc = (double)totalReceived / (double)_totalExpectedBytes * 100.0;
				MessageLabel.Text = Strings.FormatText("GameLaunchFlow/ClientReceivingFmt", perc);
				return;
			}
			MemoryStream buf = new MemoryStream();
			try
			{
				_stream.CopyTo(buf);
				buf.Position = 0L;
				_stream.Dispose();
				_stream = null;
				MessageLabel.Text = Strings.GetText("GameLaunchFlow/ClientInitializing");
				await Task.Run(() =>
				{
					BinaryReader source = new BinaryReader(buf);
					_init = App.BinarySerializer.Read<GameInit>(source);
					_game = _init.CreateGame((GameRoot g) => new MPTempSetupManager(g, isHost: false));
				});
				_game.SetMainThread(Thread.CurrentThread);
				MessageLabel.Text = Strings.GetText("GameLaunchFlow/ClientWaiting");
				_clientReadyRpc(RpcReceivers.Server);
			}
			finally
			{
				if (buf != null)
				{
					((IDisposable)buf).Dispose();
				}
			}
		}

		/// <summary>
		/// Called by the host once all clients are ready to start the game.
		/// </summary>
		protected override void StartGameRpc(MPNetworkSetupInfo setupInfo)
		{
			if (_game == null)
			{
				throw new InvalidOperationException("Host started the game before we are ready!");
			}
			Logger.Log($"Starting multiplayer game as client with {setupInfo.Players.Count} total players.");
			Logger.Log("Multiplayer Instance ID: " + setupInfo.InstanceID);
			MessageLabel.Text = Strings.GetText("GameLaunchFlow/ClientStarting");
			_game.NetManager = new MPClientManager(_gameSetupScreen, _game, _connections, setupInfo, isResync: false, _recordInputs);
			_game.NetManager.OnGameCreated(_init);
			_init = null;
			FinishedLaunch = true;
			App.Director.TryPopState(this);
		}
	}

	protected readonly ConnectionSet<RemoteConnection> _connections;

	protected readonly IChannel _streamChannel;

	protected GameRoot? _game;

	/// <summary>
	/// Called by the host when the stream of initialization data is starting to be sent.
	/// </summary>
	[RpcInvoker("StartDataStreamRpc")]
	protected readonly RpcActionInvoker<long> _startDataStreamRpc;

	/// <summary>
	/// Called by the clients to indicate that they are ready to begin the game.
	/// </summary>
	[RpcInvoker("ClientReadyRpc")]
	protected readonly RpcActionInvoker _clientReadyRpc;

	/// <summary>
	/// Called by the host once all clients are ready to start the game.
	/// </summary>
	[RpcInvoker("StartGameRpc")]
	protected readonly RpcActionInvoker<MPNetworkSetupInfo> _startGameRpc;

	/// <summary>
	/// Initializes a new GameLaunchFlow.
	/// </summary>
	private GameLaunchFlow(ConnectionSet<RemoteConnection> connections, string message, IChannel rpcChannel, IChannel streamChannel, bool isHost)
		: base(message)
	{
		if (connections == null)
		{
			throw new ArgumentNullException("connections");
		}
		_connections = connections;
		_streamChannel = streamChannel;
		RpcReflector rpcReflector = new RpcReflector(GameApp.Messenger, rpcChannel, App.BinarySerializer, isHost);
		rpcReflector.RegisterRpcsFor(this);
	}

	/// <summary>
	/// Starts the game launch flow for the host.
	/// </summary>
	public static async Task<GameRoot?> StartHostLaunchFlow(ConnectionSet<RemoteConnection> connections, ILobbyProvider lobbyProvider, IChannel rpcChannel, IChannel streamChannel, GameInit init, GameSetupScreen gameSetupScreen, bool recordInputs, bool enableDesyncDebugging)
	{
		if (init == null)
		{
			throw new ArgumentNullException("init");
		}
		HostLaunchFlow slf = new HostLaunchFlow(connections, lobbyProvider, rpcChannel, streamChannel, init, gameSetupScreen, recordInputs, enableDesyncDebugging);
		await App.Director.PushState(slf);
		if (!slf.FinishedLaunch)
		{
			return null;
		}
		return slf._game;
	}

	/// <summary>
	/// Starts the game launch flow for the client.
	/// </summary>
	public static async Task<GameRoot?> StartClientLaunchFlow(ConnectionSet<RemoteConnection> connections, IChannel rpcChannel, IChannel streamChannel, GameSetupScreen gameSetupScreen, bool recordInputs)
	{
		ClientLaunchFlow clf = new ClientLaunchFlow(connections, rpcChannel, streamChannel, gameSetupScreen, recordInputs);
		await App.Director.PushState(clf);
		if (connections.ConnectionCount == 0 || !clf.FinishedLaunch)
		{
			return null;
		}
		return clf._game;
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	protected virtual void StartDataStreamRpc(long totalBytes)
	{
		throw new InvalidOperationException();
	}

	[Rpc(Accessibility = RpcAccessibility.Clients)]
	protected virtual void ClientReadyRpc(RpcInfo rpcInfo)
	{
		throw new InvalidOperationException();
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	protected virtual void StartGameRpc(MPNetworkSetupInfo setupInfo)
	{
		throw new InvalidOperationException();
	}
}
