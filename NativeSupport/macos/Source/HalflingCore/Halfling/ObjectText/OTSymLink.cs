using System;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.ObjectText;

/// <summary>
/// Stores a symbolic link to an ObjectText node as a reference to its root node and the path to the node.
/// </summary>
public readonly struct OTSymLink : IEquatable<OTSymLink>
{
	private readonly IOTNode _root;

	private readonly string _path;

	/// <summary>
	/// Creates a new OTSymLink.
	/// </summary>
	/// <param name="root">The node's root node.</param>
	/// <param name="path">The path to the node relative to the root node.</param>
	public OTSymLink(IOTNode root, string path)
	{
		if (root == null)
		{
			throw new ArgumentNullException("root");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		_root = root;
		_path = path;
	}

	/// <summary>
	/// Creates a new OTSymLink that references the specified node.
	/// </summary>
	public OTSymLink(IOTNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node.FileRoot == null)
		{
			throw new ArgumentException("The specified node is not in an OTFile.", "node");
		}
		_root = node.FileRoot;
		_path = node.PathInFile;
	}

	/// <summary>
	/// Returns the ObjectText node linked by this OTSymLink.
	/// </summary>
	public IOTNode GetNode()
	{
		return _root.FindAtPath(_path);
	}

	/// <summary>
	/// Attempts to retrieve the ObjectText node linked by this OTSymLink.
	/// </summary>
	public bool TryGetNode([MaybeNullWhen(false)] out IOTNode node)
	{
		return _root.TryFindAtPath(_path, out node);
	}

	/// <summary>
	/// Returns whether this OTSymLink is equal to the specified other OTSymLink.
	/// </summary>
	public bool Equals(OTSymLink other)
	{
		if (object.Equals(_root, other._root))
		{
			return string.Equals(_path, other._path);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this OTSymLink is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is OTSymLink otsl)
		{
			return Equals(otsl);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this OTSymLink.
	/// </summary>
	public override int GetHashCode()
	{
		return (_root.GetHashCode() * 397) ^ _path.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this OTSymLink.
	/// </summary>
	public override string ToString()
	{
		return _root.PathWithFile + "/" + _path;
	}

	/// <summary>
	/// Returns whether the specified OTSymLink objects are equal.
	/// </summary>
	public static bool operator ==(OTSymLink left, OTSymLink right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified OTSymLink objects are not equal.
	/// </summary>
	public static bool operator !=(OTSymLink left, OTSymLink right)
	{
		return !left.Equals(right);
	}
}
