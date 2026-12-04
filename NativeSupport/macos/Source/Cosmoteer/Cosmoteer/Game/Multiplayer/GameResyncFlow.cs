using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.ObjectBits;
using Halfling.Random;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Performs the steps necessary to resync a multiplayer game.
/// </summary>
internal abstract class GameResyncFlow : ZeroButtonDialog
{
	/// <summary>
	/// Implements GameResyncFlow for the host.
	/// </summary>
	private class HostResyncFlow : GameResyncFlow
	{
		private readonly ILobbyProvider _lobbyProvider;

		private readonly HashSet<MessengerID> _clientsReady = new HashSet<MessengerID>();

		/// <summary>
		/// Gets whether the resync successfully finished.
		/// </summary>
		public bool FinishedResync { get; private set; }

		/// <summary>
		/// Creates a new HostResyncFlow.
		/// </summary>
		public HostResyncFlow(ConnectionSet<RemoteConnection> connections, ILobbyProvider lobbyProvider, IChannel rpcChannel, IChannel streamChannel, GameRoot curGame, GameSetupScreen gameSetupScreen)
			: base(connections, Strings.GetText("GameResyncFlow/HostSaving"), rpcChannel, streamChannel, isHost: true)
		{
			_lobbyProvider = lobbyProvider;
			DoHostResyncFlow(curGame, gameSetupScreen);
		}

		/// <summary>
		/// Handles the host resync flow.
		/// </summary>
		private async void DoHostResyncFlow(GameRoot curGame, GameSetupScreen gameSetupScreen)
		{
			Logger.Log("Resyncing multiplayer game as host...");
			MemoryStream ms = new MemoryStream();
			long totalLength;
			List<(ChannelStream Stream, RemoteConnection Connection, EventHandler<ConnectionClosedEventArgs<Connection>> OnClosed)> streams;
			try
			{
				await Task.Run(() =>
				{
					curGame.SaveTo(ms, out OBNode _, force: true);
				});
				AbsolutePath lastSavePath = curGame.LastSaveFile;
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
					MessageLabel.Text = Strings.FormatText("GameResyncFlow/HostSendingFmt", perc);
					await UntilUpdate();
				}
				foreach (var (stream2, connection2, onClosed2) in streams)
				{
					stream2.Dispose();
					connection2.Closed -= onClosed2;
				}
				MessageLabel.Text = Strings.GetText("GameResyncFlow/HostInitializing");
				await Task.Run(() =>
				{
					ms.Position = 0L;
					_newGame = GameRoot.Load(ms, (GameRoot g) => new MPTempSetupManager(g, isHost: true), paused: false, lastSavePath);
				});
				_newGame.SetMainThread(Thread.CurrentThread);
				MessageLabel.Text = Strings.GetText("GameResyncFlow/HostWaiting");
				while (!_connections.All((RemoteConnection c) => _clientsReady.Contains(c.TargetID)))
				{
					await UntilUpdate();
				}
				ulong instanceID = CryptoRand.Instance.UInt64();
				MPNetworkSetupInfo setupInfo = ((BaseMPManager)curGame.NetManager).CreateMPSetupInfo(instanceID);
				MessageLabel.Text = Strings.GetText("GameResyncFlow/HostResuming");
				_resumeGameRpc(setupInfo, RpcReceivers.Clients);
				_newGame.NetManager = new MPHostManager(gameSetupScreen, _lobbyProvider, _newGame, _connections, setupInfo, isResync: true, recordInputs: false);
				_newGame.NetManager.OnGameCreated(null);
				FinishedResync = true;
				App.Director.TryPopState(this);
			}
			finally
			{
				if (ms != null)
				{
					((IDisposable)ms).Dispose();
				}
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
		/// Called by the clients to indicate that they are ready to resume the game.
		/// </summary>
		protected override void ClientReadyRpc(RpcInfo rpcInfo)
		{
			_clientsReady.Add(rpcInfo.SenderID);
		}
	}

	/// <summary>
	/// Implements GameResyncFlow for the client.
	/// </summary>
	private class ClientResyncFlow : GameResyncFlow
	{
		private readonly GameSetupScreen _gameSetupScreen;

		private ChannelStream? _stream;

		private long _totalExpectedBytes;

		/// <summary>
		/// Gets whether the resync successfully finished.
		/// </summary>
		public bool FinishedResync { get; private set; }

		/// <summary>
		/// Creates a new ClientResyncFlow.
		/// </summary>
		public ClientResyncFlow(ConnectionSet<RemoteConnection> connections, IChannel rpcChannel, IChannel streamChannel, GameSetupScreen gameSetupScreen)
			: base(connections, Strings.FormatText("GameResyncFlow/ClientReceivingFmt", 0), rpcChannel, streamChannel, isHost: false)
		{
			_gameSetupScreen = gameSetupScreen;
		}

		/// <summary>
		/// Called by the host when the stream of initialization data is starting to be sent.
		/// </summary>
		protected override void StartDataStreamRpc(long totalBytes)
		{
			Logger.Log("Resyncing multiplayer game as client...");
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
				MessageLabel.Text = Strings.FormatText("GameResyncFlow/ClientReceivingFmt", perc);
				return;
			}
			MemoryStream buf = new MemoryStream();
			try
			{
				_stream.CopyTo(buf);
				buf.Position = 0L;
				_stream.Dispose();
				_stream = null;
				MessageLabel.Text = Strings.GetText("GameResyncFlow/ClientInitializing");
				await Task.Run(() =>
				{
					_newGame = GameRoot.Load(buf, (GameRoot g) => new MPTempSetupManager(g, isHost: false));
				});
				_newGame.SetMainThread(Thread.CurrentThread);
				MessageLabel.Text = Strings.GetText("GameResyncFlow/ClientWaiting");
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
		/// Called by the host once all clients are ready to resume the game.
		/// </summary>
		protected override void ResumeGameRpc(MPNetworkSetupInfo setupInfo)
		{
			if (_newGame == null)
			{
				throw new InvalidOperationException("Host resumed the game before we are ready!");
			}
			MessageLabel.Text = Strings.GetText("GameResyncFlow/ClientResuming");
			_newGame.NetManager = new MPClientManager(_gameSetupScreen, _newGame, _connections, setupInfo, isResync: true, recordInputs: false);
			_newGame.NetManager.OnGameCreated(null);
			FinishedResync = true;
			App.Director.TryPopState(this);
		}
	}

	protected readonly ConnectionSet<RemoteConnection> _connections;

	protected readonly IChannel _streamChannel;

	protected GameRoot? _newGame;

	/// <summary>
	/// Called by the host when the stream of initialization data is starting to be sent.
	/// </summary>
	[RpcInvoker("StartDataStreamRpc")]
	protected readonly RpcActionInvoker<long> _startDataStreamRpc;

	/// <summary>
	/// Called by the clients to indicate that they are ready to resume the game.
	/// </summary>
	[RpcInvoker("ClientReadyRpc")]
	protected readonly RpcActionInvoker _clientReadyRpc;

	/// <summary>
	/// Called by the host once all clients are ready to resume the game.
	/// </summary>
	[RpcInvoker("ResumeGameRpc")]
	protected readonly RpcActionInvoker<MPNetworkSetupInfo> _resumeGameRpc;

	/// <summary>
	/// Initializes a new GameResyncFlow.
	/// </summary>
	private GameResyncFlow(ConnectionSet<RemoteConnection> connections, string message, IChannel rpcChannel, IChannel streamChannel, bool isHost)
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
	/// Starts the game resync flow for the host.
	/// </summary>
	public static async Task<GameRoot?> StartHostResyncFlow(ConnectionSet<RemoteConnection> connections, ILobbyProvider lobbyProvider, IChannel rpcChannel, IChannel streamChannel, GameRoot curGame, GameSetupScreen gameSetupScreen)
	{
		HostResyncFlow hrf = new HostResyncFlow(connections, lobbyProvider, rpcChannel, streamChannel, curGame, gameSetupScreen);
		await App.Director.PushState(hrf);
		if (!hrf.FinishedResync)
		{
			return null;
		}
		hrf._newGame.OnResyncedFrom(curGame);
		return hrf._newGame;
	}

	/// <summary>
	/// Starts the game resync flow for the client.
	/// </summary>
	public static async Task<GameRoot?> StartClientResyncFlow(ConnectionSet<RemoteConnection> connections, IChannel rpcChannel, IChannel streamChannel, GameRoot curGame, GameSetupScreen gameSetupScreen)
	{
		ClientResyncFlow crf = new ClientResyncFlow(connections, rpcChannel, streamChannel, gameSetupScreen);
		await App.Director.PushState(crf);
		if (connections.ConnectionCount == 0 || !crf.FinishedResync)
		{
			return null;
		}
		crf._newGame.OnResyncedFrom(curGame);
		return crf._newGame;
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
	protected virtual void ResumeGameRpc(MPNetworkSetupInfo setupInfo)
	{
		throw new InvalidOperationException();
	}
}
