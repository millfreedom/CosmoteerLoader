using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Halfling.IO;

namespace Halfling.ObjectText;

/// <summary>
/// The base class for all nodes.
/// </summary>
public abstract class OTNode : IOTNodeEx, IOTNode
{
	/// <summary>
	/// Gets the parent of this node.
	/// </summary>
	public OTParentNode? Parent { get; private set; }

	/// <summary>
	/// Gets the OTFile in which this node resides.
	/// </summary>
	public OTFile? FileRoot
	{
		get
		{
			OTNode n = this;
			while (n.Parent != null)
			{
				n = n.Parent;
			}
			return n as OTFile;
		}
	}

	/// <summary>
	/// Gets the original OTFile that was deliberately loaded by the application and not automatically loaded to follow a reference.
	/// </summary>
	public virtual OTFile? OriginalRoot => FileRoot?.OriginalRoot;

	/// <summary>
	/// Gets the name or string-formatted index of this node.
	/// </summary>
	public string Name
	{
		get
		{
			if (Parent != null)
			{
				return Parent.NameOf(this) ?? throw new Exception("Internal error: OTNode has a parent but Parent.NameOf() returned null.");
			}
			throw new InvalidOperationException("The specified OTNode does not have a name since it is the root of an ObjectText file.");
		}
	}

	/// <summary>
	/// Gets the index of this node within its parent.
	/// </summary>
	public int Index
	{
		get
		{
			if (Parent != null)
			{
				return Parent.IndexOf(this);
			}
			throw new InvalidOperationException("The specified OTNode does not have an index since it is the root of an ObjectText file.");
		}
	}

	/// <summary>
	/// Gets the index of this node within its parent.
	/// </summary>
	public bool IsLastLocalNodeInParent
	{
		get
		{
			if (Parent != null)
			{
				return Parent.LocalChildren.IndexOf(this) == Parent.LocalChildren.Count - 1;
			}
			throw new InvalidOperationException("The specified OTNode does not have a parent since it is the root of an ObjectText file.");
		}
	}

	/// <summary>
	/// Gets the depth in FileRoot of this node.
	/// </summary>
	public int FileDepth
	{
		get
		{
			OTNode n = this;
			int i = 0;
			while (n.Parent != null)
			{
				n = n.Parent;
				i++;
			}
			return i;
		}
	}

	/// <summary>
	/// Gets the full path of this node including its file.
	/// </summary>
	public string PathWithFile
	{
		get
		{
			if (Parent != null)
			{
				return Parent.PathWithFile + "/" + Parent.NameOf(this);
			}
			AbsolutePath absolutePath = FileRoot?.FilePath;
			return "<" + (((object)absolutePath != null) ? ((string?)absolutePath) : "") + ">";
		}
	}

	/// <summary>
	/// Gets the path of this node in its file but excluding its file.
	/// </summary>
	public string PathInFile
	{
		get
		{
			if (Parent != null)
			{
				string parentPath = Parent.PathInFile;
				if (parentPath.Length > 0)
				{
					return parentPath + "/" + Parent.NameOf(this);
				}
				return Parent.NameOf(this) ?? throw new Exception("Internal error: OTNode has a parent but Parent.NameOf() returned null.");
			}
			return "";
		}
	}

	/// <summary>
	/// Gets the line and character position of this node in its file.
	/// This is the position at which it was originally read; it will not be updated if the node graph changes in memory.
	/// </summary>
	public LineCharPosition FilePos { get; }

	/// <summary>
	/// Gets the full path of this node including its file with the line and character position appended.
	/// This string will NOT be a valid node path.
	/// </summary>
	public string PathAndPosWithFile => PathWithFile + $" ({FilePos})";

	/// <summary>
	/// Initializes a new OTNode.
	/// </summary>
	internal OTNode(OTParentNode? parent, LineCharPosition filePos)
	{
		Parent = parent;
		FilePos = filePos;
	}

	/// <summary>
	/// Gets the text that describes the location of this node.
	/// </summary>
	public sealed override string ToString()
	{
		return PathAndPosWithFile;
	}

	/// <summary>
	/// Gets the text that defines this node.
	/// </summary>
	public abstract string GetDefiningText();

	/// <summary>
	/// Gets text that defines this node excluding superfluous whitespace and comments.
	/// </summary>
	public abstract string GetSignificantText();

	/// <summary>
	/// Writes the text that defines this node to the specified writer.
	/// </summary>
	public abstract void WriteTo(TextWriter writer);

	/// <summary>
	/// Formats this node using the specified formatter.
	/// </summary>
	public abstract void Format(IOTFormatter formatter);

	/// <summary>
	/// Finds the node at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns the node being referenced.</param>
	public IOTNode FindAtPath(string path, bool dereferenceFinalNode = true)
	{
		OTContext context = null;
		IOTNode ret = FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref context);
		if (ret == null)
		{
			throw new OTNavigateException("Unable to find node at path \"" + path + "\".");
		}
		return ret;
	}

	/// <summary>
	/// Finds the node at the specified path relative to this OTNode, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns the node being referenced.</param>
	/// <returns>The found node.</returns>
	public IOTNode FindAtPath(string path, OTContext? currentContext, out OTContext? foundNodeContext, bool dereferenceFinalNode = true)
	{
		IOTNode ret = FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref currentContext);
		if (ret == null)
		{
			throw new OTNavigateException("Unable to find node at path \"" + path + "\".");
		}
		foundNodeContext = currentContext;
		return ret;
	}

	/// <summary>
	/// Finds a node at the specified path or creates it if it doesn't exist.
	/// </summary>
	public IOTNode MakeAtPath(string path)
	{
		OTContext context = null;
		IOTNode ret = FindAtPath(path, new List<IOTNode>(), makePath: true, dereferenceFinalNode: false, ref context);
		if (ret == null)
		{
			throw new OTNavigateException("Unable to find or make node at path \"" + path + "\".");
		}
		return ret;
	}

	/// <summary>
	/// Finds a node at the specified path or creates it if it doesn't exist, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found or created node, containing all relevant inheritance mappings.</param>
	/// <returns>The found or created node.</returns>
	public IOTNode MakeAtPath(string path, OTContext? currentContext, out OTContext? foundNodeContext)
	{
		IOTNode ret = FindAtPath(path, new List<IOTNode>(), makePath: true, dereferenceFinalNode: false, ref currentContext);
		if (ret == null)
		{
			throw new OTNavigateException("Unable to find or make node at path \"" + path + "\".");
		}
		foundNodeContext = currentContext;
		return ret;
	}

	/// <summary>
	/// Finds a node at the specified path relative to the specified OTNode or creates it if it doesn't exist.
	/// </summary>
	public static IOTNode MakeAtPath(ref IOTNode node, string path)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		OTParentNode parent = node.Parent;
		string name = ((parent != null) ? node.Name : null);
		IOTNode ret = node.MakeAtPath(path);
		if (parent != null && node.Parent == null)
		{
			node = parent[name];
		}
		return ret;
	}

	/// <summary>
	/// Finds a node at the specified path relative to the specified OTNode or creates it if it doesn't exist, along with its inheritance context.
	/// </summary>
	/// <param name="node">The node to navigate from, which may be replaced if the path creation causes the root to be replaced.</param>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found or created node, containing all relevant inheritance mappings.</param>
	/// <returns>The found or created node.</returns>
	public static IOTNode MakeAtPath(ref IOTNode node, string path, OTContext? currentContext, out OTContext? foundNodeContext)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		OTParentNode parent = node.Parent;
		string name = ((parent != null) ? node.Name : null);
		IOTNode ret = node.MakeAtPath(path, currentContext, out foundNodeContext);
		if (parent != null && node.Parent == null)
		{
			node = parent[name];
		}
		return ret;
	}

	/// <summary>
	/// Attempts to find the OTNode at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, outputs the node being referenced.</param>
	/// <returns>Whether the node was found.</returns>
	public bool TryFindAtPath(string path, [NotNullWhen(true)] out IOTNode? node, bool dereferenceFinalNode = true)
	{
		OTContext context = null;
		node = FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref context);
		return node != null;
	}

	/// <summary>
	/// Attempts to find the OTNode at the specified path relative to this OTNode, along with its inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, outputs the node being referenced.</param>
	/// <returns>Whether the node was found.</returns>
	public bool TryFindAtPath(string path, [NotNullWhen(true)] out IOTNode? node, OTContext? currentContext, out OTContext? foundNodeContext, bool dereferenceFinalNode = true)
	{
		node = FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref currentContext);
		foundNodeContext = currentContext;
		return node != null;
	}

	/// <summary>
	/// Returns whether there exists a node at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns true only if the reference is valid.</param>
	public bool ExistsAtPath(string path, bool dereferenceFinalNode = true)
	{
		OTContext context = null;
		return FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref context) != null;
	}

	/// <summary>
	/// Returns whether there exists a node at the specified path relative to this OTNode, using the specified inheritance context.
	/// </summary>
	/// <param name="path">The path to navigate.</param>
	/// <param name="currentContext">The current inheritance context, which will be used during navigation.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns true only if the reference is valid.</param>
	/// <returns>Whether a node exists at the specified path.</returns>
	public bool ExistsAtPath(string path, OTContext? currentContext, bool dereferenceFinalNode = true)
	{
		return FindAtPath(path, new List<IOTNode>(), makePath: false, dereferenceFinalNode, ref currentContext) != null;
	}

	/// <summary>
	/// Sets the parent of this node.
	/// </summary>
	void IOTNodeEx.SetParent(OTParentNode? parent)
	{
		SetParent(parent);
	}

	/// <summary>
	/// Sets the parent of this node.
	/// </summary>
	internal virtual void SetParent(OTParentNode? parent)
	{
		Parent = parent;
	}

	/// <summary>
	/// Finds the OTNode at the specified path relative to this OTNode.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="traversed">The list of nodes traversed while finding the final node.</param>
	/// <param name="makePath">Whether a node should be created at the specified path if none was found.</param>
	/// <param name="dereferenceFinalNode">If true and the node at the specified path is a reference, returns the node being referenced.</param>
	/// <param name="currentContext">Current inheritance context mapping parent nodes to their inheritors, used when resolving ':' in paths. May be a new object after calling.</param>
	private IOTNode? FindAtPath(string path, ICollection<IOTNode> traversed, bool makePath, bool dereferenceFinalNode, ref OTContext? currentContext)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		if (traversed == null)
		{
			throw new ArgumentNullException("traversed");
		}
		if (path == "")
		{
			return this;
		}
		if (!Validator.ValidatePath(path))
		{
			throw new ArgumentException("Invalid syntax for path \"" + path + "\".", "path");
		}
		OTTokenizer tok = OTTokenizer.TokenizePath(path);
		OTToken? t = tok.Read();
		if (t.Value.Text == "&")
		{
			dereferenceFinalNode = false;
			t = tok.Read();
		}
		IOTNode cur;
		if (t.Value.Text.StartsWith("<", StringComparison.Ordinal) && t.Value.Text.EndsWith(">", StringComparison.Ordinal))
		{
			string filepath = t.Value.Text.Substring(1, t.Value.Text.Length - 2);
			cur = FileRoot?.GetReferencedFile((FilePath?)filepath);
			if (cur == null)
			{
				if (!makePath)
				{
					return null;
				}
				OTFile root = FileRoot;
				cur = ((root != null) ? new OTFile(root) : new OTFile());
			}
			t = null;
		}
		else if (t.Value.Text == "/")
		{
			cur = OriginalRoot;
			t = tok.Read();
		}
		else if (t.Value.Text == "~")
		{
			cur = FileRoot;
			t = null;
		}
		else if (t.Value.Text == ".")
		{
			cur = this;
			t = null;
		}
		else
		{
			cur = this;
		}
		OTToken valueOrDefault = t.GetValueOrDefault();
		if (!t.HasValue)
		{
			valueOrDefault = tok.Read();
			t = valueOrDefault;
		}
		while (t.Value.Text != "")
		{
			if (cur is OTReferenceNode r)
			{
				if (traversed.Contains(r))
				{
					throw new OTNavigateException("Reference at " + r.PathAndPosWithFile + " is circular.");
				}
				traversed.Add(r);
				cur = r.FindFinalTarget(currentContext, out OTContext refContext);
				OTContext.MergeContexts(refContext, currentContext, out currentContext);
			}
			if (t.Value.Text == "^")
			{
				if (cur is OTListNodeEx l)
				{
					cur = l.InheritanceList;
				}
				else
				{
					if (!(cur is OTGroupNodeEx g))
					{
						return null;
					}
					cur = g.InheritanceList;
				}
			}
			else if (t.Value.Text == "..")
			{
				if (cur?.Parent == null)
				{
					return null;
				}
				cur = cur.Parent;
			}
			else if (t.Value.Text == ":")
			{
				if (currentContext != null && cur != null)
				{
					while (true)
					{
						IOTNode inheritor = currentContext.GetInheritor(cur, reportInheritanceUsed: true);
						if (inheritor == null)
						{
							break;
						}
						cur = inheritor;
					}
				}
			}
			else if (cur is OTParentNode p)
			{
				if (p.TryGetNode(t.Value.Text, currentContext, out OTParentNode.ChildWithContext<IOTNode> childInfo))
				{
					cur = childInfo.Child;
					OTContext.MergeContexts(childInfo.Context, currentContext, out currentContext);
				}
				else
				{
					if (!makePath)
					{
						return null;
					}
					if (p is OTGroupNode && t.Value.IsIdentifier())
					{
						cur = p.LocalChildren.Add(t.Value.Text + ";")[0];
					}
					else if (p is OTListNode && t.Value.Text == "#")
					{
						cur = p.LocalChildren.Add("?")[0];
					}
					else
					{
						if (!(p is OTListNode) || !t.Value.IsIndex() || int.Parse(t.Value.Text) != p.Count)
						{
							return null;
						}
						cur = p.LocalChildren.Add("?")[0];
					}
				}
			}
			else
			{
				if (!makePath || !(cur is OTVoidNode))
				{
					return null;
				}
				if (t.Value.Text == "#" || (t.Value.IsIndex() && int.Parse(t.Value.Text) == 0))
				{
					cur = OTListNode.Replace(cur, 1, (string[]?)null)[0];
				}
				else
				{
					if (!t.Value.IsIdentifier())
					{
						return null;
					}
					cur = OTGroupNode.Replace(cur, new string[1] { t.Value.Text }, (string[]?)null)[t.Value.Text];
				}
			}
			t = tok.Read();
		}
		OTReferenceNode reference = cur as OTReferenceNode;
		if ((reference != null) & dereferenceFinalNode)
		{
			if (traversed.Contains(reference))
			{
				throw new OTNavigateException("Reference at " + cur.PathAndPosWithFile + " is circular.");
			}
			traversed.Add(reference);
			cur = reference.FindFinalTarget(currentContext, out OTContext refContext2);
			OTContext.MergeContexts(refContext2, currentContext, out currentContext);
		}
		return cur;
	}
}
