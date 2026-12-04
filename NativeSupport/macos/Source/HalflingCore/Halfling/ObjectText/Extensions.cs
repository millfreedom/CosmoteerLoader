using System;
using System.Linq;

namespace Halfling.ObjectText;

/// <summary>
/// Contains various extension methods for dealing with tokens.
/// </summary>
internal static class Extensions
{
	private static readonly char[] NEWLINE_CHARS = new char[2] { '\n', '\r' };

	/// <summary>
	/// Returns whether the specified token is significant
	/// </summary>
	public static bool IsInsignificant(this OTToken token)
	{
		return token.Text.IsInsignificant();
	}

	/// <summary>
	/// Returns whether the specified token is significant
	/// </summary>
	public static bool IsInsignificant(this string token)
	{
		if (token == null)
		{
			throw new ArgumentNullException("token");
		}
		if (token.Length > 0)
		{
			if (token[0] != ' ' && token[0] != '\n' && token[0] != '\r' && token[0] != '\t' && token[0] != '\\' && !token.StartsWith("/*", StringComparison.Ordinal))
			{
				return token.StartsWith("//", StringComparison.Ordinal);
			}
			return true;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified token is quoted.
	/// </summary>
	public static bool IsQuoted(this OTToken token)
	{
		return token.Text.IsQuoted();
	}

	/// <summary>
	/// Returns whether the specified token is quoted.
	/// </summary>
	public static bool IsQuoted(this string token)
	{
		if (token == null)
		{
			throw new ArgumentNullException("token");
		}
		if (token.Length > 0)
		{
			if (token.StartsWith("\"", StringComparison.Ordinal) || token.StartsWith("@\"", StringComparison.Ordinal))
			{
				return token.EndsWith("\"", StringComparison.Ordinal);
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified token is a valid identifier.
	/// </summary>
	public static bool IsIdentifier(this OTToken token)
	{
		return token.Text.IsIdentifier();
	}

	/// <summary>
	/// Returns whether the specified token is a valid identifier.
	/// </summary>
	public static bool IsIdentifier(this string token)
	{
		if (token == null)
		{
			throw new ArgumentNullException("token");
		}
		if (token.Length > 0)
		{
			if (char.IsDigit(token[0]))
			{
				return false;
			}
			if (token[0] == '#')
			{
				if (token.Length >= 2)
				{
					return _IsValid(1);
				}
				return false;
			}
			return _IsValid(0);
		}
		return false;
		bool _IsValid(int startIndex)
		{
			bool hasNonDot = false;
			for (int i = startIndex; i < token.Length; i++)
			{
				char c = token[i];
				if (!char.IsLetterOrDigit(c))
				{
					switch (c)
					{
					case '_':
						break;
					default:
						return false;
					case '.':
						continue;
					}
				}
				hasNonDot = true;
			}
			return hasNonDot;
		}
	}

	/// <summary>
	/// Returns whether the specified token is a valid index.
	/// </summary>
	public static bool IsIndex(this OTToken token)
	{
		return token.Text.IsIndex();
	}

	/// <summary>
	/// Returns whether the specified token is a valid index.
	/// </summary>
	public static bool IsIndex(this string token)
	{
		if (token == null)
		{
			throw new ArgumentNullException("token");
		}
		return token.All(char.IsDigit);
	}

	/// <summary>
	/// Returns whether the specified token contains a newline character that hasn't been suppressed using a backslash.
	/// </summary>
	public static bool IsUnsuppressedNewLine(this OTToken token)
	{
		return token.Text.IsUnsuppressedNewLine();
	}

	/// <summary>
	/// Returns whether the specified token contains a newline character that hasn't been suppressed using a backslash.
	/// </summary>
	public static bool IsUnsuppressedNewLine(this string token)
	{
		int newlineIndex = token.IndexOfAny(NEWLINE_CHARS);
		if (newlineIndex >= 0)
		{
			int backslashIndex = token.IndexOf('\\');
			if (backslashIndex >= 0)
			{
				return backslashIndex > newlineIndex;
			}
			return true;
		}
		return false;
	}
}
