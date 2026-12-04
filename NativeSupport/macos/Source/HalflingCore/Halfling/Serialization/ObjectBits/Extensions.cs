using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.ObjectBits;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Contains extension methods useful for ObjectBits serialization.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Returns a node at the specified path relative to the specified OBNode, making it if necessary.
	/// If an empty string is passed, simply returns the passed OBNode.
	/// </summary>
	public static OBNode MakeAtPath(this OBNode node, string path)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		int startIndex = 0;
		for (int i = 0; i <= path.Length; i++)
		{
			if (i >= path.Length || path[i] == '/')
			{
				if (i > startIndex)
				{
					string subStr = path.Substring(startIndex, i - startIndex);
					node = node.GetOrMakeChild(subStr);
				}
				startIndex = i + 1;
			}
		}
		return node;
	}

	/// <summary>
	/// Returns a node at the specified path relative to the specified OBNode.
	/// If an empty string is passed, simply returns the passed OBNode.
	/// </summary>
	public static OBNode GetAtPath(this OBNode node, string path)
	{
		if (!node.TryGetAtPath(path, out OBNode ret))
		{
			throw new InvalidOperationException("Could not find node at path \"" + path + "\".");
		}
		return ret;
	}

	/// <summary>
	/// Returns a node at the specified path relative to the specified OBNode.
	/// If an empty string is passed, simply returns the passed OBNode.
	/// </summary>
	public static bool TryGetAtPath(this OBNode node, string path, [MaybeNullWhen(false)] out OBNode found)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		int startIndex = 0;
		for (int i = 0; i <= path.Length; i++)
		{
			if (i < path.Length && path[i] != '/')
			{
				continue;
			}
			if (i > startIndex)
			{
				string subStr = path.Substring(startIndex, i - startIndex);
				switch (node.NodeType)
				{
				case OBNodeType.ChildMap:
				{
					if (node.TryGetChild(subStr, out OBNode childNode))
					{
						node = childNode;
						break;
					}
					found = null;
					return false;
				}
				case OBNodeType.ChildList:
				{
					if (int.TryParse(subStr, out var index) && index >= 0 && index < node.ChildCount)
					{
						node = node[index];
						break;
					}
					found = null;
					return false;
				}
				default:
					found = null;
					return false;
				}
			}
			startIndex = i + 1;
		}
		found = node;
		return true;
	}

	/// <summary>
	/// Returns whether there exists a node at the specified path relative to the specified OBNode.
	/// If any empty string is passed, simply returns true.
	/// </summary>
	public static bool ExistsAtPath(this OBNode node, string path)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		int startIndex = 0;
		for (int i = 0; i <= path.Length; i++)
		{
			if (i < path.Length && path[i] != '/')
			{
				continue;
			}
			if (i > startIndex)
			{
				string subStr = path.Substring(startIndex, i - startIndex);
				switch (node.NodeType)
				{
				case OBNodeType.ChildMap:
				{
					if (!node.TryGetChild(subStr, out OBNode childNode))
					{
						return false;
					}
					node = childNode;
					break;
				}
				case OBNodeType.ChildList:
				{
					if (!int.TryParse(subStr, out var index) && index >= 0 && index < node.ChildCount)
					{
						return false;
					}
					node = node[index];
					break;
				}
				default:
					return false;
				}
			}
			startIndex = i + 1;
		}
		return true;
	}
}
