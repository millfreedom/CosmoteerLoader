using System;
using Halfling.IO;

namespace Halfling.ObjectText;

/// <summary>
/// Thrown when there was an error parsing an ObjectText file.
/// </summary>
public class OTParseException : ApplicationException
{
	/// <summary>
	/// Gets the token that caused the error, or null if no token was involved.
	/// </summary>
	public OTToken? Token { get; }

	/// <summary>
	/// Gets the path of the file that caused the error.
	/// </summary>
	public AbsolutePath? FilePath { get; }

	internal OTParseException()
	{
	}

	internal OTParseException(string message)
		: base(message)
	{
	}

	internal OTParseException(string message, OTToken token, AbsolutePath? filepath = null)
		: base(message)
	{
		Token = token;
		FilePath = filepath;
	}

	internal OTParseException(string message, Exception innerException)
		: base(message, innerException)
	{
	}

	internal OTParseException(string message, Exception innerException, OTToken token, AbsolutePath? filepath = null)
		: base(message, innerException)
	{
		Token = token;
		FilePath = filepath;
	}

	internal OTParseException(OTToken token, AbsolutePath? filepath = null)
		: this(GetMessage(token, filepath), token, filepath)
	{
	}

	/// <summary>
	/// Returns the message to display for the specified token and filepath.
	/// </summary>
	private static string GetMessage(OTToken token, AbsolutePath? filepath)
	{
		if (!(filepath != null))
		{
			return $"Unexpected {(token.IsEndOfFile ? "EOF" : StringTools.FormatString(token.Text, forceFormat: true))} at position {token.Position}.";
		}
		return $"Unexpected {(token.IsEndOfFile ? "EOF" : StringTools.FormatString(token.Text, forceFormat: true))} at position {token.Position} in file \"{filepath}\".";
	}
}
