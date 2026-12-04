using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Halfling.IO;

/// <summary>
/// Stores an absolute path to a file, directory, or drive.
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
public class AbsolutePath : FilePath
{
	/// <summary>
	/// Creates a new AbsolutePath initialized to the current folder.
	/// </summary>
	public AbsolutePath()
	{
	}

	/// <summary>
	/// Creates a new AbsolutePath initialized to the specified path string.
	/// </summary>
	public AbsolutePath(string path)
		: base(path)
	{
	}

	/// <summary>
	/// Creates a new AbsolutePath by combining the specified directory and filename.
	/// </summary>
	public AbsolutePath(string directory, string filename)
		: base(directory, filename)
	{
	}

	/// <summary>
	/// Creates a new AbsolutePath by combining the specified paths.
	/// </summary>
	public AbsolutePath(params string[] paths)
		: base(paths)
	{
	}

	/// <summary>
	/// Creates a new AbsolutePath by combining the specified paths.
	/// </summary>
	public AbsolutePath(params FilePath[] paths)
		: base(paths)
	{
	}

	/// <summary>
	/// Deserializes an AbsolutePath from a generic serial stream.
	/// </summary>
	[GenericConstructor]
	protected AbsolutePath(GenericSerialReader reader, MemberInfo member)
		: base(reader, member)
	{
	}

	/// <summary>
	/// Deserializes an AbsolutePath from an ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	protected AbsolutePath(ObjectTextSerializer s, IOTNode node, MemberInfo member)
		: base(s, node, member)
	{
	}

	/// <summary>
	/// Modifies the specified path after it is created by the base class.
	/// </summary>
	protected override string ModifyPath(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			path = ".";
		}
		return Path.GetFullPath(path);
	}

	/// <summary>
	/// Appends the specified path2 to path1.
	/// </summary>
	public static AbsolutePath operator /(AbsolutePath path1, string path2)
	{
		return new AbsolutePath(path1, path2);
	}

	/// <summary>
	/// Appends the specified path2 to path1.
	/// </summary>
	public static AbsolutePath operator /(AbsolutePath path1, FilePath path2)
	{
		return new AbsolutePath(path1, path2);
	}

	/// <summary>
	/// Explicitly casts a string to an AbsolutePath.
	/// </summary>
	[return: NotNullIfNotNull("path")]
	public static explicit operator AbsolutePath?(string? path)
	{
		if (path == null)
		{
			return null;
		}
		return new AbsolutePath(path);
	}
}
