using System;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Contains various multiplayer-related constants.
/// </summary>
internal static class MPConfig
{
	public const int AppID = 70435250;

	public const int DefaultPort = 35862;

	public const int DefaultLanBroadcastPort = 35863;

	public const int MaxPlayers = 8;

	public const int ObserverTeam = -5;

	public const int MaxPlayerNameLength = 20;

	public const int MaxGameNameLength = 30;

	public const int MaxChatTextLength = 200;

	public const int MaxShipsPerPlayer = 5;

	/// <summary>
	/// Gets the port to use for network communication, which will be the DefaultPort unless it has been overridden on the command line.
	/// </summary>
	public static int Port
	{
		get
		{
			string[] args = Environment.GetCommandLineArgs();
			int index = args.IndexOf("--port");
			if (index >= 0)
			{
				return ushort.Parse(args[index + 1]);
			}
			return 35862;
		}
	}

	/// <summary>
	/// Gets the port to which LAN messages are broadcast, which will be the DefaultPort unless it has been overridden on the command line.
	/// </summary>
	public static int LanBroadcastPort
	{
		get
		{
			string[] args = Environment.GetCommandLineArgs();
			int index = args.IndexOf("--broadcast-port");
			if (index >= 0)
			{
				return ushort.Parse(args[index + 1]);
			}
			return 35863;
		}
	}
}
