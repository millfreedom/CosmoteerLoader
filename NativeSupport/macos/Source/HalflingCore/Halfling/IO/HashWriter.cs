using System.IO;
using System.Security.Cryptography;
using System.Text;
using Halfling.Pooling;

namespace Halfling.IO;

/// <summary>
/// A subclass of BinaryWriter that assists in generating hashes of the data written to it.
/// </summary>
public class HashWriter : BinaryWriter
{
	/// <summary>
	/// Creates a new HashWriter.
	/// </summary>
	public HashWriter()
		: base(new MemoryStream())
	{
	}

	/// <summary>
	/// Computes a hash of the data that has been written to this HashWriter.
	/// </summary>
	public byte[] ComputeHash()
	{
		using MD5 md5 = MD5.Create();
		MemoryStream ms = (MemoryStream)BaseStream;
		return md5.ComputeHash(ms.GetBuffer(), 0, (int)ms.Length);
	}

	/// <summary>
	/// Computes a hash of the data that has been written to this HashWriter
	/// and returns the hash as a hexidecimal string.
	/// </summary>
	public string ComputeHashString()
	{
		byte[] hash = ComputeHash();
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			for (int i = 0; i < hash.Length; i++)
			{
				sb.Append(hash[i].ToString("x2"));
			}
			return sb.ToString();
		}
	}
}
