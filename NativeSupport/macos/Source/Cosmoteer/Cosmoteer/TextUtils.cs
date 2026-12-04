using System.Globalization;
using System.Text;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Pooling;

namespace Cosmoteer;

/// <summary>
/// Contains various methods for sanitize player-entered text.
/// </summary>
internal static class TextUtils
{
	/// <summary>
	/// Sanitizes the specified ship name to make it conform to ship name standards.
	/// </summary>
	public static string SanitizeShipName(string? shipName)
	{
		shipName = ((shipName != null) ? shipName.RemoveInvalidChars() : null);
		if (string.IsNullOrWhiteSpace(shipName))
		{
			return Strings.GetText("Misc/DefaultShipName");
		}
		return shipName;
	}

	/// <summary>
	/// Sanitizes the specified player name to make it conform to player name standards.
	/// </summary>
	public static string SanitizePlayerName(string? playerName)
	{
		playerName = ((playerName != null) ? playerName.Trim().RemoveInvalidChars().Truncate(20) : null);
		if (string.IsNullOrWhiteSpace(playerName))
		{
			return Strings.GetText("Multiplayer/DefaultPlayerName");
		}
		return playerName;
	}

	/// <summary>
	/// Sanitizes the specified multiplayer game name to make it conform to game name standards.
	/// </summary>
	public static string SanitizeMPGameName(string? gameName)
	{
		gameName = ((gameName != null) ? gameName.Trim().RemoveInvalidChars().Truncate(30) : null);
		if (string.IsNullOrWhiteSpace(gameName))
		{
			return Strings.GetText("Multiplayer/DefaultGameName");
		}
		return gameName;
	}

	/// <summary>
	/// Sanitizes the specified mod name to make it conform to name standards.
	/// </summary>
	public static string SanitizeModName(string? modName)
	{
		modName = ((modName != null) ? modName.Trim().RemoveInvalidChars() : null);
		if (string.IsNullOrWhiteSpace(modName))
		{
			return Strings.GetText("Misc/Unknown");
		}
		return modName;
	}

	/// <summary>
	/// Sanitizes a line of chat text sent by a player.
	/// </summary>
	public static string SanitizeChatText(string text)
	{
		return text.Trim().RemoveInvalidChars().Truncate(200);
	}

	/// <summary>
	/// Removes all invalid characters from the specified string.
	/// </summary>
	private static string RemoveInvalidChars(this string str)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			foreach (char c in str)
			{
				switch (char.GetUnicodeCategory(c))
				{
				case UnicodeCategory.UppercaseLetter:
				case UnicodeCategory.LowercaseLetter:
				case UnicodeCategory.TitlecaseLetter:
				case UnicodeCategory.ModifierLetter:
				case UnicodeCategory.OtherLetter:
				case UnicodeCategory.DecimalDigitNumber:
				case UnicodeCategory.LetterNumber:
				case UnicodeCategory.OtherNumber:
				case UnicodeCategory.SpaceSeparator:
				case UnicodeCategory.ConnectorPunctuation:
				case UnicodeCategory.DashPunctuation:
				case UnicodeCategory.OpenPunctuation:
				case UnicodeCategory.ClosePunctuation:
				case UnicodeCategory.InitialQuotePunctuation:
				case UnicodeCategory.FinalQuotePunctuation:
				case UnicodeCategory.OtherPunctuation:
				case UnicodeCategory.MathSymbol:
				case UnicodeCategory.CurrencySymbol:
				case UnicodeCategory.ModifierSymbol:
				case UnicodeCategory.OtherSymbol:
					sb.Append(c);
					break;
				}
			}
			return sb.ToString();
		}
	}
}
