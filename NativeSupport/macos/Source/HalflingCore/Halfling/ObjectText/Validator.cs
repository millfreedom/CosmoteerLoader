using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Halfling.ObjectText;

/// <summary>
/// Contains methods to validate ObjectText path strings.
/// </summary>
internal static class Validator
{
	private static readonly Regex PATH_RE = new Regex("^\\s*&?\\s*(#?(\\w|(?<=\\w\\.*)\\.|\\.(?=\\w\\.*))+|\\^|~|\\.|\\.\\.|:|<(.*)>|#)?\\s*(/\\s*((\\w|(?<=\\w\\.*)\\.|\\.(?=\\w\\.*))+|\\^|\\.\\.|:|#)\\s*)*/?\\s*$", RegexOptions.Compiled);

	private static readonly char[] INVALID_FILE_PATH_CHARS = Path.GetInvalidPathChars();

	/// <summary>
	/// Validates the syntax of the specified path string.
	/// </summary>
	public static bool ValidatePath(string path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		Match m = PATH_RE.Match(path);
		if (m.Success)
		{
			if (path.Contains("<"))
			{
				string filePath = m.Groups[2].Value;
				return filePath.All((char c) => INVALID_FILE_PATH_CHARS.All((char c2) => c != c2));
			}
			return true;
		}
		return false;
	}
}
