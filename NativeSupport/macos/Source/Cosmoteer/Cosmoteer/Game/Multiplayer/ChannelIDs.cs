namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Contains integer identifiers to use for network channels.
/// </summary>
internal static class ChannelIDs
{
	public const byte InputTick = 0;

	public const byte HostUpdate = 1;

	public const byte GameRpc = 2;

	public const byte Chat = 3;

	public const byte GameSetupRpc = 4;

	public const byte GameLaunchFlowRpc = 5;

	public const byte GameLaunchFlowStream = 6;

	public const byte GameUpdate = 7;

	public const byte PlayerUpdate = 8;

	public const byte GameResyncRpc = 9;

	public const byte GameResyncStream = 10;

	public const byte ModeRpc = 11;
}
