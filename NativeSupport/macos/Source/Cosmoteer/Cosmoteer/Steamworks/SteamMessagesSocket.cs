using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using Halfling;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Timing;
using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Implements IVirtualSocket by wrapping the ISteamNetworkingMessages API.
/// </summary>
internal class SteamMessagesSocket : IVirtualSocket
{
	private static readonly Time EP_EXPIRE_AFTER = 60f;

	private static readonly Time EP_EXPIRE_CHECK_INTERVAL = 10f;

	private readonly IVirtualSocket _ipSocket;

	private readonly bool _ownsIPSocket;

	private readonly nint[] _receivedMessages = new nint[100];

	private readonly Dictionary<SteamNetworkingIdentity, SteamEndPoint> _endPoints = new Dictionary<SteamNetworkingIdentity, SteamEndPoint>();

	private Time _lastEPExpireTime;

	private static readonly Time SEND_ERROR_LOG_INTERVAL = 5f;

	private readonly Dictionary<EResult, Time> _lastSendErrorLogTimes = new Dictionary<EResult, Time>();

	/// <summary>
	/// Gets the maximum size of a packet that can be sent.
	/// </summary>
	public int MaxPacketSize => 1200;

	/// <summary>
	/// Gets the EndPoint to which messages should be sent for broadcasting, or null if broadcasting isn't supported.
	/// </summary>
	public EndPoint? BroadcastEndPoint => null;

	/// <summary>
	/// Invoked when a packet is received.
	/// May be called on any thread.
	/// </summary>
	public event PacketReceiveHandler? PacketReceivedAsync;

	/// <summary>
	/// Creates a new SteamMessagesSocket for the specified ISteamNetworkingMessages channel.
	/// </summary>
	public SteamMessagesSocket(IVirtualSocket ipSocket, bool ownsIPSocket = true)
	{
		if (ipSocket == null)
		{
			throw new ArgumentNullException("ipSocket");
		}
		_ipSocket = ipSocket;
		_ipSocket.PacketReceivedAsync += OnIPMessageReceived;
		_ownsIPSocket = ownsIPSocket;
		SteamNetworkingUtils.InitRelayNetworkAccess();
		SetConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin, int.MaxValue);
		SetConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax, int.MaxValue);
		Steam.RegisterCallback<SteamNetworkingMessagesSessionRequest_t>(OnSessionRequest);
		Steam.RegisterCallback<SteamNetworkingMessagesSessionFailed_t>(OnSessionFailed);
		App.Director.FrameStarting += OnReceiveMessages;
	}

	/// <summary>
	/// Sends a packet to the specified destination.
	/// </summary>
	public unsafe bool SendPacket(MessageData data, EndPoint destination)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (destination == null)
		{
			throw new ArgumentNullException("destination");
		}
		if (destination is IPEndPoint ipDest)
		{
			return _ipSocket.SendPacket(data, ipDest);
		}
		if (!(destination is SteamEndPoint dest))
		{
			throw new ArgumentException("Destination must be a SteamEndPoint.", "destination");
		}
		if (App.Clock != null)
		{
			dest.LastUsed = App.Clock.Time;
		}
		SteamNetworkingIdentity id = dest.SteamID;
		fixed (byte* ptr = data.GetStream().GetBuffer())
		{
			EResult r = SteamNetworkingMessages.SendMessageToUser(ref id, (nint)ptr, (uint)data.Length, 37, 0);
			if (r != EResult.k_EResultOK)
			{
				LogSendError(r, dest);
			}
			return r == EResult.k_EResultOK;
		}
	}

	/// <summary>
	/// Returns diagnostic text describing the Steam networking session with the specified destination.
	/// </summary>
	public string? GetDiagnosticText(EndPoint destination)
	{
		if (!(destination is SteamEndPoint { SteamID: var id }))
		{
			return _ipSocket.GetDiagnosticText(destination);
		}
		ESteamNetworkingConnectionState state = SteamNetworkingMessages.GetSessionConnectionInfo(ref id, out var info, out var status);
		if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_None)
		{
			return "Steam session: none";
		}
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(21, 1, stringBuilder);
			handler.AppendLiteral("Steam session state: ");
			handler.AppendFormatted(state);
			stringBuilder2.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
			handler.AppendLiteral("End reason: ");
			handler.AppendFormatted(FormatEndReason(info.m_eEndReason));
			stringBuilder3.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(43, 4, stringBuilder);
			handler.AppendLiteral("Remote address: ");
			handler.AppendFormatted(info.m_addrRemote);
			handler.AppendLiteral(" (POP ");
			handler.AppendFormatted(info.m_idPOPRemote);
			handler.AppendLiteral(", relay POP ");
			handler.AppendFormatted(info.m_idPOPRelay);
			handler.AppendLiteral(", flags ");
			handler.AppendFormatted(info.m_nFlags);
			handler.AppendLiteral(")");
			stringBuilder4.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder5 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
			handler.AppendLiteral("Ping: ");
			handler.AppendFormatted(status.m_nPing);
			handler.AppendLiteral(" ms");
			stringBuilder5.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(24, 2, stringBuilder);
			handler.AppendLiteral("Quality: local ");
			handler.AppendFormatted(status.m_flConnectionQualityLocal);
			handler.AppendLiteral(", remote ");
			handler.AppendFormatted(status.m_flConnectionQualityRemote);
			stringBuilder6.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder7 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder);
			handler.AppendLiteral("Out: ");
			handler.AppendFormatted(status.m_flOutPacketsPerSec);
			handler.AppendLiteral(" pkt/s, ");
			handler.AppendFormatted(status.m_flOutBytesPerSec);
			handler.AppendLiteral(" B/s");
			stringBuilder7.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder8 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(16, 2, stringBuilder);
			handler.AppendLiteral("In: ");
			handler.AppendFormatted(status.m_flInPacketsPerSec);
			handler.AppendLiteral(" pkt/s, ");
			handler.AppendFormatted(status.m_flInBytesPerSec);
			handler.AppendLiteral(" B/s");
			stringBuilder8.AppendLine(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder9 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(75, 4, stringBuilder);
			handler.AppendLiteral("Send rate: ");
			handler.AppendFormatted(status.m_nSendRateBytesPerSecond);
			handler.AppendLiteral(" B/s, pending unreliable ");
			handler.AppendFormatted(status.m_cbPendingUnreliable);
			handler.AppendLiteral(" B, pending reliable ");
			handler.AppendFormatted(status.m_cbPendingReliable);
			handler.AppendLiteral(" B, queue time ");
			handler.AppendFormatted(status.m_usecQueueTime.m_SteamNetworkingMicroseconds);
			handler.AppendLiteral(" us");
			stringBuilder9.AppendLine(ref handler);
			return sb.ToString().TrimEnd();
		}
	}

	/// <summary>
	/// Closes this virtual socket.
	/// </summary>
	public void Close()
	{
		Steam.UnregisterCallback<SteamNetworkingMessagesSessionRequest_t>(OnSessionRequest);
		Steam.UnregisterCallback<SteamNetworkingMessagesSessionFailed_t>(OnSessionFailed);
		App.Director.FrameStarting -= OnReceiveMessages;
		_ipSocket.PacketReceivedAsync -= OnIPMessageReceived;
		if (_ownsIPSocket)
		{
			_ipSocket.Close();
		}
	}

	/// <summary>
	/// Will be called every frame to check for and receive any incoming messages.
	/// </summary>
	private unsafe void OnReceiveMessages(object? sender, EventArgs e)
	{
		Time now = App.Clock.Time;
		int count = SteamNetworkingMessages.ReceiveMessagesOnChannel(0, _receivedMessages, _receivedMessages.Length);
		for (int i = 0; i < count; i++)
		{
			SteamNetworkingMessage_t msg = Marshal.PtrToStructure<SteamNetworkingMessage_t>(_receivedMessages[i]);
			using (MessageData data = MessageData.Alloc((byte*)msg.m_pData, msg.m_cbSize))
			{
				SteamEndPoint senderEP = GetEndPoint(msg.m_identityPeer);
				senderEP.LastUsed = now;
				PacketReceivedAsync?.Invoke(data, senderEP);
			}
			SteamNetworkingMessage_t.Release(_receivedMessages[i]);
		}
		if (now - EP_EXPIRE_CHECK_INTERVAL > _lastEPExpireTime)
		{
			ExpireEndPoints(now);
			_lastEPExpireTime = now;
		}
	}

	/// <summary>
	/// Called when we receive a session request from another player.
	/// </summary>
	private static void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
	{
		SteamNetworkingMessages.AcceptSessionWithUser(ref request.m_identityRemote);
	}

	/// <summary>
	/// Called when Steam reports that a session with another player has failed.
	/// Steam does not recover these on its own, so log the reason for diagnosing lost connections.
	/// (Sends to that player will restart the session because of AutoRestartBrokenSession.)
	/// </summary>
	private static void OnSessionFailed(SteamNetworkingMessagesSessionFailed_t failure)
	{
		SteamNetConnectionInfo_t info = failure.m_info;
		Logger.Log($"Steam networking session with {info.m_identityRemote} failed: state {info.m_eState}, reason {FormatEndReason(info.m_eEndReason)}, remote address {info.m_addrRemote} (POP {info.m_idPOPRemote}, relay POP {info.m_idPOPRelay}, flags {info.m_nFlags})");
	}

	/// <summary>
	/// Logs a failed send result, at most once per result type every SEND_ERROR_LOG_INTERVAL to avoid flooding the log.
	/// </summary>
	private void LogSendError(EResult result, SteamEndPoint dest)
	{
		Time now = App.Clock?.Time ?? Time.Zero;
		if (_lastSendErrorLogTimes.TryGetValue(result, out var lastLog) && now < lastLog + SEND_ERROR_LOG_INTERVAL)
		{
			return;
		}
		_lastSendErrorLogTimes[result] = now;
		Logger.Log($"Steam networking send to {dest} failed: {result}");
		string diagnostics = GetDiagnosticText(dest);
		if (diagnostics != null)
		{
			string[] array = diagnostics.Split('\n');
			foreach (string line in array)
			{
				Logger.Log("\t" + line.TrimEnd('\r'));
			}
		}
	}

	/// <summary>
	/// Formats a Steam connection end reason code as its enum name, if it has one.
	/// </summary>
	private static string FormatEndReason(int endReason)
	{
		if (!Enum.IsDefined(typeof(ESteamNetConnectionEnd), endReason))
		{
			return endReason.ToString();
		}
		return $"{(ESteamNetConnectionEnd)endReason} ({endReason})";
	}

	/// <summary>
	/// Called when a message is received from the wrapped IP socket.
	/// </summary>
	private void OnIPMessageReceived(MessageData data, EndPoint sender)
	{
		PacketReceivedAsync?.Invoke(data, sender);
	}

	/// <summary>
	/// Returns the cached SteamEndPoint object for the specified Steam ID and channel, creating it if necessary.
	/// </summary>
	private SteamEndPoint GetEndPoint(SteamNetworkingIdentity id)
	{
		if (!_endPoints.TryGetValue(id, out SteamEndPoint ret))
		{
			_endPoints.Add(id, ret = new SteamEndPoint(id));
		}
		return ret;
	}

	/// <summary>
	/// Called when any old end points should be expired.
	/// </summary>
	private void ExpireEndPoints(Time now)
	{
		TempList<SteamNetworkingIdentity> toRemove = null;
		foreach (var (id, sep) in _endPoints)
		{
			if (now - EP_EXPIRE_AFTER > sep.LastUsed)
			{
				if (toRemove == null)
				{
					toRemove = TempList<SteamNetworkingIdentity>.Alloc();
				}
				toRemove.Add(id);
			}
		}
		if (toRemove != null)
		{
			for (int i = 0; i < toRemove.Count; i++)
			{
				_endPoints.Remove(toRemove[i]);
			}
			toRemove.Dispose();
		}
	}

	/// <summary>
	/// Sets a Steam networking config value.
	/// </summary>
	private unsafe static void SetConfig(ESteamNetworkingConfigValue param, float value)
	{
		SteamNetworkingUtils.SetConfigValue(param, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Float, (nint)(&value));
	}

	/// <summary>
	/// Sets a Steam networking config value.
	/// </summary>
	private unsafe static void SetConfig(ESteamNetworkingConfigValue param, int value)
	{
		SteamNetworkingUtils.SetConfigValue(param, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, (nint)(&value));
	}
}
