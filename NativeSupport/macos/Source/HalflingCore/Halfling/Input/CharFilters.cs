using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Halfling.Input;

/// <summary>
/// Contains a number of useful CharFilter methods.
/// </summary>
public static class CharFilters
{
	private static readonly IEnumerable<char> INVALID_FILE_CHARS = Path.GetInvalidFileNameChars();

	private static readonly IEnumerable<char> INVALID_PATH_CHARS = Path.GetInvalidPathChars().Concat(new char[2] { '*', '?' });

	/// <summary>
	/// Accepts all characters.
	/// </summary>
	public static char All(char typedChar)
	{
		return typedChar;
	}

	/// <summary>
	/// Accepts only non-newline characters.
	/// </summary>
	public static char NonNewline(char typedChar)
	{
		if (typedChar != '\n')
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only letters, digits, and underscores.
	/// </summary>
	public static char Identifier(char typedChar)
	{
		if (char.IsLetterOrDigit(typedChar) || typedChar == '_')
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only non-whitespace characters.
	/// </summary>
	public static char NonWhiteSpace(char typedChar)
	{
		if (!char.IsWhiteSpace(typedChar))
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only alphabetical characters.
	/// </summary>
	public static char Alphabetical(char typedChar)
	{
		if (char.IsLetter(typedChar))
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only numeric characters.
	/// </summary>
	public static char Numeric(char typedChar)
	{
		if (char.IsNumber(typedChar))
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only alphabetical or numeric characters.
	/// </summary>
	public static char AlphaNumeric(char typedChar)
	{
		if (char.IsLetterOrDigit(typedChar))
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only digits, minuses, and decimal points.
	/// </summary>
	public static char SignedDecimal(char typedChar)
	{
		if (char.IsDigit(typedChar) || typedChar == '-' || typedChar == '.')
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only digits, minuses, and decimal points.
	/// </summary>
	public static char UnsignedDecimal(char typedChar)
	{
		if (char.IsDigit(typedChar) || typedChar == '.')
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only digits and minuses.
	/// </summary>
	public static char SignedInteger(char typedChar)
	{
		if (char.IsDigit(typedChar) || typedChar == '-')
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only digits.
	/// </summary>
	public static char UnsignedInteger(char typedChar)
	{
		if (char.IsDigit(typedChar))
		{
			return typedChar;
		}
		return '\0';
	}

	/// <summary>
	/// Accepts only hexadecimal characters.
	/// </summary>
	public static char Hexadecimal(char typedChar)
	{
		if (char.IsDigit(typedChar))
		{
			return typedChar;
		}
		switch (typedChar)
		{
		case 'a':
		case 'b':
		case 'c':
		case 'd':
		case 'e':
		case 'f':
			return char.ToUpper(typedChar);
		case 'A':
		case 'B':
		case 'C':
		case 'D':
		case 'E':
		case 'F':
			return typedChar;
		default:
			return '\0';
		}
	}

	/// <summary>
	/// Accepts only valid file name characters.
	/// </summary>
	public static char FileName(char typedChar)
	{
		if (INVALID_FILE_CHARS.Contains(typedChar))
		{
			return '\0';
		}
		return typedChar;
	}

	/// <summary>
	/// Accepts only valid file path characters.
	/// </summary>
	public static char FilePath(char typedChar)
	{
		if (INVALID_PATH_CHARS.Contains(typedChar))
		{
			return '\0';
		}
		return typedChar;
	}
}
