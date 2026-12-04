using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Contains static methods useful for multiplayer UI.
/// </summary>
internal static class MPTools
{
	/// <summary>
	/// Returns the message to display when the specified player leaves a multiplayer game.
	/// </summary>
	public static string GetPlayerLeaveMessage(string playerName, PlayerLeaveCause cause)
	{
		return cause switch
		{
			PlayerLeaveCause.Left => Strings.FormatText("GameSetupScreen/PlayerLeftFmt", playerName), 
			PlayerLeaveCause.Disconnected => Strings.FormatText("GameSetupScreen/PlayerDisconnectedFmt", playerName), 
			PlayerLeaveCause.Kicked => Strings.FormatText("GameSetupScreen/PlayerKickedFmt", playerName), 
			_ => throw new ArgumentOutOfRangeException("cause", cause, null), 
		};
	}
}
