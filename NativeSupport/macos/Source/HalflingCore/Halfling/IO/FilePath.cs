using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Halfling.IO;

/// <summary>
/// Stores a path to a file, directory, or drive.
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
public class FilePath : IEquatable<FilePath>, IComparable<FilePath>, IGenericSerializable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>
{
	public static readonly char AltDirectorySeparatorChar = Path.AltDirectorySeparatorChar;

	public static readonly char DirectorySeparatorChar = Path.DirectorySeparatorChar;

	public static readonly char PathSeparatorChar = Path.PathSeparator;

	public static readonly char VolumeSeparatorChar = Path.VolumeSeparatorChar;

	private static bool? p_isCaseSensitive;

	private static readonly StringComparer s_stringComparer = (IsCaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);

	[PortableHash]
	private readonly string _path;

	/// <summary>
	/// Gets an AbsolutePath object identifying the current working directory of the application.
	/// </summary>
	public static AbsolutePath CurrentDirectory => new AbsolutePath(Environment.CurrentDirectory);

	/// <summary>
	/// Gets whether the local filesystem is case sensitive.
	/// </summary>
	public static bool IsCaseSensitive
	{
		get
		{
			bool valueOrDefault = p_isCaseSensitive == true;
			if (!p_isCaseSensitive.HasValue)
			{
				valueOrDefault = _GetCaseSensitive();
				p_isCaseSensitive = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
			static bool _GetCaseSensitive()
			{
				string tmp = Path.GetTempPath();
				if (System.IO.Directory.Exists(tmp.ToUpper()))
				{
					return !System.IO.Directory.Exists(tmp.ToLower());
				}
				return true;
			}
		}
	}

	/// <summary>
	/// Gets the directory portion of this FilePath.
	/// </summary>
	public FilePath Directory
	{
		get
		{
			string str = Path.GetDirectoryName(_path);
			if (string.IsNullOrEmpty(str))
			{
				return (FilePath?)".";
			}
			return (FilePath?)str;
		}
	}

	/// <summary>
	/// Gets the filename portion of this FilePath.
	/// </summary>
	public FilePath Filename => (FilePath?)Path.GetFileName(_path);

	/// <summary>
	/// Gets the filename portion of this AbsolutePath without the extension.
	/// </summary>
	public string FilenameWithoutExtension => (FilePath?)Path.GetFileNameWithoutExtension(_path);

	/// <summary>
	/// Gets the absolute path to this path.
	/// </summary>
	public AbsolutePath AbsolutePath => (this as AbsolutePath) ?? ((AbsolutePath?)_path);

	/// <summary>
	/// Gets the root directory information (such as 'C:\') of this path.
	/// </summary>
	public FilePath? Root => (FilePath?)Path.GetPathRoot(_path);

	/// <summary>
	/// Gets whether this path contains absolute path information.
	/// </summary>
	public bool IsRooted => Path.IsPathRooted(_path);

	/// <summary>
	/// Gets whether this path explicitly starts with a ./ or .\ to indicate the current working directory.
	/// </summary>
	public bool IsExplicitCurrentDirectory
	{
		get
		{
			if (!_path.StartsWith("./", StringComparison.Ordinal))
			{
				return _path.StartsWith(".\\", StringComparison.Ordinal);
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the extension portion of this FilePath.
	/// </summary>
	public string Extension => Path.GetExtension(_path);

	/// <summary>
	/// Gets whether this path includes a file name extension.
	/// </summary>
	public bool HasExtension => Path.HasExtension(_path);

	/// <summary>
	/// Gets whether this FilePath references a file as opposed to a directory or drive.
	/// </summary>
	public bool IsPathToFile => Path.GetFileName(_path) != "";

	/// <summary>
	/// Creates a new FilePath initialized to the current folder.
	/// </summary>
	public FilePath()
		: this(".")
	{
	}

	/// <summary>
	/// Creates a new FilePath initialized to the specified path string.
	/// </summary>
	public FilePath(string path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		_path = ModifyPath(path);
	}

	/// <summary>
	/// Creates a new FilePath by combining the specified directory and filename.
	/// </summary>
	public FilePath(string directory, string filename)
		: this(Path.Combine(directory, filename))
	{
	}

	/// <summary>
	/// Creates a new FilePath by combining the specified paths.
	/// </summary>
	public FilePath(params string[] paths)
	{
		_path = "";
		foreach (string p in paths)
		{
			_path = Path.Combine(_path, p);
		}
		_path = ModifyPath(_path);
	}

	/// <summary>
	/// Creates a new FilePath by combining the specified paths.
	/// </summary>
	public FilePath(params FilePath[] paths)
	{
		_path = "";
		foreach (FilePath p in paths)
		{
			_path = Path.Combine(_path, p);
		}
		_path = ModifyPath(_path);
	}

	/// <summary>
	/// Deserializes a new FilePath from a generic serial stream.
	/// </summary>
	[GenericConstructor]
	protected FilePath(GenericSerialReader reader, MemberInfo member)
	{
		_path = ModifyPath(reader.Read<string>(ReadFlags.None, null, member));
	}

	/// <summary>
	/// Deserializes a new FilePath from an ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	protected FilePath(ObjectTextSerializer s, IOTNode node, MemberInfo member)
	{
		_path = (string)s.Read(node, typeof(string), ReadFlags.None, null, member);
		if (!Path.IsPathRooted(_path) && !_path.StartsWith("./", StringComparison.Ordinal) && !_path.StartsWith(".\\", StringComparison.Ordinal))
		{
			_path = Path.Combine(node.FileRoot.FilePath.Directory, _path);
		}
		_path = ModifyPath(_path);
	}

	/// <summary>
	/// Returns whether this FilePath is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is FilePath p)
		{
			return Equals(p);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this FilePath is equal to the specified FilePath.
	/// </summary>
	public bool Equals(FilePath? path)
	{
		if ((object)path != null)
		{
			return s_stringComparer.Equals(_path, path._path);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this FilePath.
	/// </summary>
	public override int GetHashCode()
	{
		return s_stringComparer.GetHashCode(_path);
	}

	/// <summary>
	/// Compares this FilePath to the specified FilePath.
	/// </summary>
	public int CompareTo(FilePath? path)
	{
		return s_stringComparer.Compare(_path, path?._path);
	}

	/// <summary>
	/// Serializes this FilePath to a generic serial stream.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string path = _path.Replace(DirectorySeparatorChar, '/');
		writer.Write(path, WriteFlags.None, null, member);
	}

	/// <summary>
	/// Serializes this FilePath to an ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		FilePath relativePath = node.FileRoot?.FilePath?.Directory.GetRelativePathTo(this) ?? new AbsolutePath(this);
		string path = relativePath._path.Replace(DirectorySeparatorChar, '/');
		s.Write(node, path, WriteFlags.None, null, member);
	}

	/// <summary>
	/// Gets the string representation of this FilePath.
	/// </summary>
	public override string ToString()
	{
		return _path;
	}

	/// <summary>
	/// Returns a new string that is this path with its extension changed to the specified extension.
	/// </summary>
	public FilePath ChangeExtension(string extension)
	{
		return (FilePath?)Path.ChangeExtension(_path, extension);
	}

	/// <summary>
	/// Returns the relative path between this path and the specified path.
	/// </summary>
	public FilePath GetRelativePathTo(FilePath path)
	{
		return (FilePath?)Path.GetRelativePath(this, path);
	}

	/// <summary>
	/// Returns whether this path is a sub-path of the specified path.
	/// </summary>
	public bool IsSubPathOf(FilePath path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		Uri us = new Uri(Path.GetFullPath(_path) + Path.DirectorySeparatorChar);
		Uri them = new Uri(Path.GetFullPath(path._path) + Path.DirectorySeparatorChar);
		return them.IsBaseOf(us);
	}

	/// <summary>
	/// Returns whether creating a new file in this folder with the specified filename is valid.
	/// </summary>
	public bool IsNewFileValid(string filename)
	{
		if (filename == null)
		{
			throw new ArgumentNullException("filename");
		}
		if (!IsValidFileName(filename))
		{
			return false;
		}
		string path = Path.Combine(_path, filename);
		if (!File.Exists(path))
		{
			return !System.IO.Directory.Exists(path);
		}
		return false;
	}

	/// <summary>
	/// Returns an array containing the characters that are not allowed in file names.
	/// </summary>
	public static char[] GetInvalidFileNameChars()
	{
		return Path.GetInvalidFileNameChars();
	}

	/// <summary>
	/// Returns an array containing the characters that are not allowed in path names.
	/// </summary>
	public static char[] GetInvalidPathChars()
	{
		return Path.GetInvalidPathChars();
	}

	/// <summary>
	/// Returns whether the specified filename is valid.
	/// </summary>
	public static bool IsValidFileName(string filename)
	{
		if (filename == null)
		{
			throw new ArgumentNullException("filename");
		}
		if (filename.Length > 0)
		{
			return filename.IndexOfAny(GetInvalidFileNameChars()) < 0;
		}
		return false;
	}

	/// <summary>
	/// Returns a random folder name or file name.
	/// </summary>
	public static FilePath GetRandomFileName()
	{
		return (FilePath?)Path.GetRandomFileName();
	}

	/// <summary>
	/// Creates a uniquely named, zero-byte temporary file on disk and returns the full path of that file.
	/// </summary>
	public static FilePath GetTempFileName()
	{
		return (FilePath?)Path.GetTempFileName();
	}

	/// <summary>
	/// Should be overridden by a derived class to modify the specified path after it is created by the base class.
	/// </summary>
	protected virtual string ModifyPath(string path)
	{
		return path;
	}

	/// <summary>
	/// Appends the specified path2 to path1.
	/// </summary>
	public static FilePath operator /(FilePath path1, string path2)
	{
		return new FilePath(path1, path2);
	}

	/// <summary>
	/// Gets whether the specified Paths are equal.
	/// </summary>
	public static bool operator ==(FilePath? path1, FilePath? path2)
	{
		return object.Equals(path1, path2);
	}

	/// <summary>
	/// Gets whether the specified Paths are not equal.
	/// </summary>
	public static bool operator !=(FilePath? path1, FilePath? path2)
	{
		return !object.Equals(path1, path2);
	}

	/// <summary>
	/// Explicitly casts a string to a FilePath.
	/// </summary>
	[return: NotNullIfNotNull("path")]
	public static explicit operator FilePath?(string? path)
	{
		if (path == null)
		{
			return null;
		}
		return new FilePath(path);
	}

	/// <summary>
	/// Implicitly casts a FilePath to a string.
	/// </summary>
	[return: NotNullIfNotNull("path")]
	public static implicit operator string?(FilePath? path)
	{
		return path?._path;
	}
}
