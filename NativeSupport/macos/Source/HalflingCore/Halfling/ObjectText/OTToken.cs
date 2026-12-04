using System;

namespace Halfling.ObjectText;

/// <summary>
/// Stores the contents of a single string token read from a character stream.
/// </summary>
public readonly struct OTToken : IEquatable<OTToken>
{
	public static readonly OTToken Empty = new OTToken(string.Empty);

	public static readonly OTToken EndOfFile = default;

	private readonly string? _text;

	/// <summary>
	/// Gets whether this OTToken represents the end of the file.
	/// </summary>
	public bool IsEndOfFile => _text == null;

	/// <summary>
	/// Gets this OTToken's text.
	/// </summary>
	public string Text => _text ?? string.Empty;

	/// <summary>
	/// Gets the line and character position of this OTToken in the file from which it was parsed.
	/// </summary>
	public LineCharPosition Position { get; }

	/// <summary>
	/// Creates a new OTToken initialized to the specified text.
	/// </summary>
	public OTToken(string? text)
	{
		_text = text;
		Position = default;
	}

	/// <summary>
	/// Creates a new OTToken initialized to the specified text and position.
	/// </summary>
	public OTToken(string? text, LineCharPosition pos)
	{
		_text = text;
		Position = pos;
	}

	/// <summary>
	/// Returns whether this OTToken is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is OTToken t)
		{
			return Equals(t);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this OTToken is equal to the specified OTToken.
	/// </summary>
	public bool Equals(OTToken token)
	{
		if (Text == token.Text)
		{
			return Position == token.Position;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this OTToken.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Text.GetHashCode();
		return hash * 23 + Position.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this OTToken.
	/// </summary>
	public override string ToString()
	{
		string text = (IsEndOfFile ? "EOF" : StringTools.FormatString(Text, forceFormat: true));
		return $"{text},{Position}";
	}

	/// <summary>
	/// Returns whether the specified OTToken objects are equal.
	/// </summary>
	public static bool operator ==(OTToken token1, OTToken token2)
	{
		return token1.Equals(token2);
	}

	/// <summary>
	/// Returns whether the specified OTToken objects are not equal.
	/// </summary>
	public static bool operator !=(OTToken token1, OTToken token2)
	{
		return !token1.Equals(token2);
	}
}
