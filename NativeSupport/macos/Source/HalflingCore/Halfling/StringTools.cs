using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace Halfling;

/// <summary>
/// Contains misc helper methods.
/// </summary>
public static class StringTools
{
	/// <summary>
	/// Deformats the specified string. If surrounded by quotes, will be parsed as a C#-style string.
	/// </summary>
	public static string DeformatString(string s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		string str = s.Trim();
		if (str.StartsWith("@\"", StringComparison.Ordinal) && str.EndsWith("\"", StringComparison.Ordinal))
		{
			str = str.Substring(2, str.Length - 3);
			return str.Replace("\"\"", "\"");
		}
		if (str.StartsWith("\"", StringComparison.Ordinal) && str.EndsWith("\"", StringComparison.Ordinal))
		{
			StringReader sr = new StringReader(str);
			StringBuilder ret = new StringBuilder(str.Length);
			Span<char> code = stackalloc char[4];
			bool reading = false;
			while (sr.Peek() != -1)
			{
				char c = (char)sr.Read();
				if (reading)
				{
					switch (c)
					{
					case '"':
						reading = false;
						break;
					case '\\':
						c = char.ToLower((char)sr.Read());
						switch (c)
						{
						case '"':
							ret.Append('"');
							break;
						case '\\':
							ret.Append('\\');
							break;
						case 'a':
							ret.Append('\a');
							break;
						case 'b':
							ret.Append('\b');
							break;
						case 'f':
							ret.Append('\f');
							break;
						case 'n':
							ret.Append('\n');
							break;
						case 'r':
							ret.Append('\r');
							break;
						case 't':
							ret.Append('\t');
							break;
						case 'v':
							ret.Append('\v');
							break;
						case '0':
							ret.Append('\0');
							break;
						case 'u':
						{
							sr.Read(code);
							char c2 = (char)int.Parse(code, NumberStyles.HexNumber);
							ret.Append(c2);
							break;
						}
						default:
							throw new ArgumentException($"Escape sequence \"\\{c}\" not recognized in string \"{s}\".");
						}
						break;
					case '\n':
						throw new ArgumentException("Carriage return characters are not permitted inside of quoted regions in string \"" + s + "\".");
					default:
						ret.Append(c);
						break;
					}
				}
				else if (c == '"')
				{
					reading = true;
				}
				else if (!char.IsWhiteSpace(c))
				{
					throw new ArgumentException("Only whitespace characters are allowed outside of quoted regions in string \"" + s + "\".");
				}
			}
			return ret.ToString();
		}
		return str;
	}

	/// <summary>
	/// Formats the specified string. If contains special characters, will be formatted as a C#-style string.
	/// </summary>
	/// <param name="forceFormat">If true, the string will always be formatted as a C#-style string even it it contains no special characters.</param>
	/// <param name="includeQuotes">If true and the string has been formatted C#-style, then the beginning and end quotes will be included.</param>
	public static string FormatString(string s, bool forceFormat = false, bool includeQuotes = true)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (forceFormat || ShouldFormat(s))
		{
			StringBuilder ret = new StringBuilder(s.Length);
			if (includeQuotes)
			{
				ret.Append("\"");
			}
			foreach (char c in s)
			{
				switch (c)
				{
				case '"':
					ret.Append("\\\"");
					break;
				case '\\':
					ret.Append("\\\\");
					break;
				case '\a':
					ret.Append("\\a");
					break;
				case '\b':
					ret.Append("\\b");
					break;
				case '\f':
					ret.Append("\\f");
					break;
				case '\n':
					ret.Append("\\n");
					break;
				case '\r':
					ret.Append("\\r");
					break;
				case '\t':
					ret.Append("\\t");
					break;
				case '\v':
					ret.Append("\\v");
					break;
				case '\0':
					ret.Append("\\0");
					break;
				default:
					ret.Append(c);
					break;
				}
			}
			if (includeQuotes)
			{
				ret.Append("\"");
			}
			return ret.ToString();
		}
		return s;
	}

	/// <summary>
	/// Replaces characters in the specified string that have special meaning in XML with their XML escape codes.
	/// </summary>
	public static string EscapeForXml(string str)
	{
		return SecurityElement.Escape(str);
	}

	/// <summary>
	/// Removes all trailing whitespace characters from a <see cref="T:System.Text.StringBuilder" />.
	/// </summary>
	public static StringBuilder TrimEnd(this StringBuilder sb)
	{
		if (sb.Length == 0)
		{
			return sb;
		}
		int i = sb.Length - 1;
		while (i >= 0 && char.IsWhiteSpace(sb[i]))
		{
			i--;
		}
		if (i < sb.Length - 1)
		{
			sb.Length = i + 1;
		}
		return sb;
	}

	/// <summary>
	/// Returns whether the specified string should be formatted.
	/// </summary>
	private static bool ShouldFormat(IEnumerable<char> s)
	{
		foreach (char c in s)
		{
			if (char.IsWhiteSpace(c))
			{
				return true;
			}
			switch (c)
			{
			case '\a':
			case '\b':
			case '\t':
			case '\n':
			case '\v':
			case '\f':
			case '\r':
			case '"':
			case '\\':
				return true;
			}
		}
		return false;
	}
}
