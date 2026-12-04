using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;

namespace Halfling.ObjectText;

/// <summary>
/// A node which stores a symbolic reference to another OTNode.
/// </summary>
public abstract class OTReferenceNode : OTNode
{
	private string[] _targetTokens;

	private string _target;

	/// <summary>
	/// Gets or sets the target of this reference.
	/// </summary>
	public string Target
	{
		get
		{
			return _target;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != _target)
			{
				if (!Validator.ValidatePath(value))
				{
					throw new ArgumentException("The specified target is not a valid path.");
				}
				string formattedTarget = StringTools.FormatString(value);
				Parse(OTTokenizer.TokenizeFile(new StringReader(formattedTarget)));
				TargetChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether this node has any terminating whitespace which means it doesn't require a terminator.
	/// </summary>
	public bool HasTerminatingWhitespace
	{
		get
		{
			if (Parent != null)
			{
				return Parent.LocalChildren.ChildHasTerminatingWhitespace(this);
			}
			throw new InvalidOperationException("The specified OTFieldNode does not have a parent.");
		}
	}

	/// <summary>
	/// Invoked when the target node of this OTReferenceNode has changed.
	/// </summary>
	public event EventHandler<EventArgs>? TargetChanged;

	/// <summary>
	/// Initializes a new OTReferenceNode.
	/// </summary>
	internal OTReferenceNode(OTParentNode parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
	}

	/// <summary>
	/// Replaces the specified old node with a new OTReferenceNode with the specified target.
	/// </summary>
	public static OTReferenceNode Replace(IOTNode oldNode, IOTNode target)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		string path = ((oldNode.FileRoot == target.FileRoot) ? ("~/" + target.PathInFile) : target.PathWithFile);
		return Replace(oldNode, path);
	}

	/// <summary>
	/// Replaces the specified old node with a new OTReferenceNode with the specified target.
	/// </summary>
	public static OTReferenceNode Replace(IOTNode oldNode, string target)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		OTReferenceNode ret;
		if (!(oldNode is OTReferenceNode oldRefNode))
		{
			if (oldNode is IOTGroupedNode)
			{
				ret = (OTReferenceNode)oldNode.Parent.LocalChildren.Replace(oldNode, oldNode.Name + "=&.;")[0];
			}
			else
			{
				if (!(oldNode is IOTListedNode))
				{
					throw new Exception("Internal error: Unable to determine type of oldNode.");
				}
				ret = (OTReferenceNode)oldNode.Parent.LocalChildren.Replace(oldNode, "&.")[0];
			}
		}
		else
		{
			ret = oldRefNode;
		}
		ret.Target = target;
		return ret;
	}

	/// <summary>
	/// Gets the text that defines this OTReferenceNode.
	/// </summary>
	public override string GetDefiningText()
	{
		StringBuilder ret = new StringBuilder();
		string[] targetTokens = _targetTokens;
		foreach (string t in targetTokens)
		{
			ret.Append(t);
		}
		return ret.ToString();
	}

	/// <summary>
	/// Gets text that defines this OTReferenceNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		StringBuilder ret = new StringBuilder();
		string[] targetTokens = _targetTokens;
		foreach (string t in targetTokens)
		{
			if (!t.IsInsignificant())
			{
				ret.Append(t);
			}
		}
		return ret.ToString();
	}

	/// <summary>
	/// Writes the text that defines this OTReferenceNode to the specified writer.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		string[] targetTokens = _targetTokens;
		foreach (string t in targetTokens)
		{
			writer.Write(t);
		}
	}

	/// <summary>
	/// Finds the final node referenced by this OTReferenceNode.
	/// </summary>
	/// <returns>The found node or if itself is a OTReferenceNode then the OTNode it finally references.</returns>
	public IOTNode FindFinalTarget()
	{
		if (!TryFindFinalTarget(out IOTNode ret))
		{
			throw new OTNavigateException($"Unable to find final target \"{_target}\" of Reference at path {PathAndPosWithFile}.");
		}
		return ret;
	}

	/// <summary>
	/// Finds the final node referenced by this OTReferenceNode.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <returns>The found node or if itself is an OTReferenceNode then the OTNode it finally references.</returns>
	public IOTNode FindFinalTarget(OTContext? currentContext, out OTContext? foundNodeContext)
	{
		if (!TryFindFinalTarget(out IOTNode ret, currentContext, out foundNodeContext))
		{
			throw new OTNavigateException($"Unable to find final target \"{_target}\" of Reference at path {PathAndPosWithFile}.");
		}
		return ret;
	}

	/// <summary>
	/// Attempts to find the final node referenced by this OTReferenceNode.
	/// </summary>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <returns>Whether the node was found.</returns>
	public bool TryFindFinalTarget([MaybeNullWhen(false)] out IOTNode node)
	{
		OTParentNode root = GetFindRoot();
		if (root == null)
		{
			node = null;
			return false;
		}
		return root.TryFindAtPath(_target, out node);
	}

	/// <summary>
	/// Attempts to find the final node referenced by this OTReferenceNode.
	/// </summary>
	/// <param name="node">The found node or null if it was not found.</param>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	/// <param name="foundNodeContext">The inheritance context for the found node, containing all relevant inheritance mappings.</param>
	/// <returns>Whether the node was found.</returns>
	public bool TryFindFinalTarget([MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext, out OTContext? foundNodeContext)
	{
		OTParentNode root = GetFindRoot();
		if (root == null)
		{
			node = null;
			foundNodeContext = null;
			return false;
		}
		if (root.TryFindAtPath(_target, out node, currentContext, out foundNodeContext))
		{
			ModifyOutputContext(node, ref foundNodeContext);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there exists a node at the path specified by this OTReferenceNode or by any other OTReferenceNode which this OTReferenceNode directly or indirectly references.
	/// </summary>
	public bool FinalTargetExists()
	{
		return GetFindRoot()?.ExistsAtPath(_target) ?? false;
	}

	/// <summary>
	/// Returns whether there exists a node at the path specified by this OTReferenceNode or by any other OTReferenceNode which this OTReferenceNode directly or indirectly references.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be used and merged with any newly discovered inheritance during navigation.</param>
	public bool FinalTargetExists(OTContext? currentContext)
	{
		return GetFindRoot()?.ExistsAtPath(_target, currentContext) ?? false;
	}

	/// <summary>
	/// Returns the OTParentNode to which the reference is relative.
	/// </summary>
	protected virtual OTParentNode? GetFindRoot()
	{
		return Parent;
	}

	/// <summary>
	/// Parses this reference.
	/// </summary>
	private void Parse(OTTokenizer tok)
	{
		Parse(tok.Read(), tok, null, out var _, out var _);
	}

	/// <summary>
	/// Parses this reference.
	/// </summary>
	/// <param name="init">The initial token defining this reference.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="out1">Insignificant whitespace before stop token.</param>
	/// <param name="out2">The stop token.</param>
	private protected void Parse(OTToken init, OTTokenizer tok, StopRule? parentStop, out OTToken out1, out OTToken out2)
	{
		List<OTToken> tokens = new List<OTToken>();
		tokens.Add(init);
		OTToken t;
		while (true)
		{
			t = tok.Read();
			if (t.Text == ";" || t.Text == "," || t.IsEndOfFile || (parentStop != null && parentStop(t)) || t.IsUnsuppressedNewLine())
			{
				break;
			}
			tokens.Add(t);
		}
		if (tokens[tokens.Count - 1].IsInsignificant())
		{
			out1 = tokens[tokens.Count - 1];
			tokens.RemoveAt(tokens.Count - 1);
		}
		else
		{
			out1 = OTToken.Empty;
		}
		out2 = t;
		_targetTokens = tokens.ConvertAll((OTToken oTToken) => oTToken.Text).ToArray();
		_target = ParseTarget(tokens);
	}

	/// <summary>
	/// Parses a target from the specified tokens.
	/// </summary>
	private string ParseTarget(IList<OTToken> tokens)
	{
		StringBuilder ret = new StringBuilder();
		foreach (OTToken t in tokens)
		{
			if (t.IsQuoted())
			{
				ret.Append(StringTools.DeformatString(t.Text));
			}
			else
			{
				ret.Append(t.Text);
			}
		}
		string retStr = ret.ToString();
		if (!Validator.ValidatePath(retStr))
		{
			throw new OTParseException($"The reference target at {tokens[0].Position} in file \"{FileRoot?.FilePath}\" is not a valid path: {retStr}", tokens[0], FileRoot?.FilePath);
		}
		return retStr;
	}

	/// <summary>
	/// Can be overridden in derived classes to modify the output inheritance context.
	/// </summary>
	protected virtual void ModifyOutputContext(IOTNode targetNode, ref OTContext? context)
	{
	}
}
