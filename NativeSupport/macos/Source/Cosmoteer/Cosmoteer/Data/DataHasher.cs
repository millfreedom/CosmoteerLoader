using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Halfling.IO;
using Halfling.Logging;

namespace Cosmoteer.Data;

/// <summary>
/// Hashes all of the game data and outputs the results to the 'datahash' file.
/// </summary>
internal static class DataHasher
{
	private static readonly AbsolutePath[] HASH_PATHS = new AbsolutePath[1] { Paths.DataFolder };

	private const string DATAHASH_FILE = "datahash";

	/// <summary>
	/// Returns a hash code that represents the current game data.
	/// </summary>
	public static string CalculateDataHash()
	{
		using MD5 md5 = MD5.Create();
		AbsolutePath[] hASH_PATHS = HASH_PATHS;
		foreach (AbsolutePath path in hASH_PATHS)
		{
			HashPath(path, md5);
		}
		md5.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
		return BitConverter.ToString(md5.Hash).Replace("-", "").ToLower();
	}

	/// <summary>
	/// Hashes the game data and creates/updates the 'datahash' file.
	/// </summary>
	public static void GenerateDatahashFile()
	{
		string hash = CalculateDataHash();
		using FileStream fs = new FileStream("datahash", FileMode.Create, FileAccess.Write);
		using BinaryWriter w = new BinaryWriter(fs);
		w.Write(hash);
	}

	/// <summary>
	/// Returns true if the current game data's hash code matches that stored in the 'datahash' file.
	/// </summary>
	public static bool ValidateDataHash()
	{
		if (!File.Exists("datahash"))
		{
			return false;
		}
		try
		{
			string expectedHash;
			using (FileStream fs = new FileStream("datahash", FileMode.Open, FileAccess.Read))
			{
				using BinaryReader r = new BinaryReader(fs);
				expectedHash = r.ReadString();
			}
			string actualHash = CalculateDataHash();
			Logger.Log("Actual data hash: " + actualHash);
			Logger.Log("Expected data hash: " + expectedHash);
			return actualHash == expectedHash;
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			return false;
		}
	}

	/// <summary>
	/// Generates a hash code for the specified path, recursively.
	/// </summary>
	private static void HashPath(string path, MD5 md5)
	{
		if (Path.GetFileName(path).StartsWith("source.", StringComparison.Ordinal) || Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal))
		{
			return;
		}
		if (Directory.Exists(path))
		{
			DirectoryInfo di = new DirectoryInfo(path);
			if ((di.Attributes & FileAttributes.Hidden) != 0)
			{
				return;
			}
			foreach (string file in from p in Directory.GetFiles(path, "*.rules")
				orderby p
				select p)
			{
				HashPath(file, md5);
			}
			string[] directories = Directory.GetDirectories(path);
			foreach (string subdir in directories)
			{
				HashPath(subdir, md5);
			}
		}
		else if ((File.GetAttributes(path) & FileAttributes.Hidden) == 0)
		{
			byte[] pathBytes = Encoding.UTF8.GetBytes(path);
			md5.TransformBlock(pathBytes, 0, pathBytes.Length, pathBytes, 0);
			byte[] contentBytes = File.ReadAllBytes(path);
			md5.TransformBlock(contentBytes, 0, contentBytes.Length, contentBytes, 0);
		}
	}
}
