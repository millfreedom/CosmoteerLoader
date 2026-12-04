using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Halfling.ObjectText;

/// <summary>
/// A node which stores a single text value.
/// </summary>
public abstract class OTFieldNode : OTNode
{
	private string[] _valueTokens;

	private string _value;

	/// <summary>
	/// Gets or sets the text value of this OTFieldNode.
	/// </summary>
	public string Value
	{
		get
		{
			return _value;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != _value)
			{
				bool force = ((PreferQuotedValue || value.Length == 0 || value.Contains("&") || value.Contains(";") || value.Contains(",") || value.Contains("{") || value.Contains("}") || value.Contains("[") || value.Contains("]") || value.Contains("?") || value.Contains(":")) ? true : false);
				string formattedValue = StringTools.FormatString(value, force);
				Parse(OTTokenizer.TokenizeFile(new StringReader(formattedValue)), updatePreferQuotedValue: false);
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// If true, the value always be put inside quotation marks. If false, it will only be put inside quotation marks if it contains characters that must be inside quotes.
	/// This will be set when this OTFieldNode is first parsed to match whether its value is quoted or not.
	/// </summary>
	public bool PreferQuotedValue { get; set; }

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
	/// Invoked when the value text of this OTFieldNode has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Initializes a new OTFieldNode.
	/// </summary>
	internal OTFieldNode(OTParentNode parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
	}

	/// <summary>
	/// Replaces the specified old node with a new OTFieldNode with the specified value.
	/// </summary>
	public static OTFieldNode Replace(IOTNode oldNode, string value)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		if (value == null)
		{
			throw new ArgumentNullException("value");
		}
		OTFieldNode ret;
		if (!(oldNode is OTFieldNode))
		{
			if (oldNode is IOTGroupedNode)
			{
				ret = (OTFieldNode)oldNode.Parent.LocalChildren.Replace(oldNode, oldNode.Name + "=X;")[0];
			}
			else
			{
				if (!(oldNode is IOTListedNode))
				{
					throw new Exception("Internal error: Unable to determine type of oldNode.");
				}
				ret = (OTFieldNode)oldNode.Parent.LocalChildren.Replace(oldNode, "X")[0];
			}
		}
		else
		{
			ret = (OTFieldNode)oldNode;
		}
		ret.Value = value;
		return ret;
	}

	/// <summary>
	/// Gets the text that defines this node.
	/// </summary>
	public override string GetDefiningText()
	{
		StringBuilder ret = new StringBuilder();
		string[] valueTokens = _valueTokens;
		foreach (string t in valueTokens)
		{
			ret.Append(t);
		}
		return ret.ToString();
	}

	/// <summary>
	/// Gets text that defines this node excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		StringBuilder ret = new StringBuilder();
		string[] valueTokens = _valueTokens;
		foreach (string t in valueTokens)
		{
			if (t.IsInsignificant())
			{
				ret.Append(" ");
			}
			else
			{
				ret.Append(t);
			}
		}
		return ret.ToString();
	}

	/// <summary>
	/// Writes the text that defines this node to the specified writer.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		string[] valueTokens = _valueTokens;
		foreach (string t in valueTokens)
		{
			writer.Write(t);
		}
	}

	/// <summary>
	/// Parses this OTFieldNode.
	/// </summary>
	private void Parse(OTTokenizer tok, bool updatePreferQuotedValue)
	{
		Parse(tok.Read(), tok, null, updatePreferQuotedValue, out var _, out var _);
	}

	/// <summary>
	/// Parses this OTFieldNode.
	/// </summary>
	/// <param name="init">The initial token defining this OTFieldNode.</param>
	/// <param name="tok">OTTokenizer stream from which tokens are read.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="updatePreferQuotedValue">If true, the PreferQuotedValue property will be updated to match the parsed value.</param>
	/// <param name="out1">Insignificant text before stop token.</param>
	/// <param name="out2">The stop token.</param>
	private protected void Parse(OTToken init, OTTokenizer tok, StopRule? parentStop, bool updatePreferQuotedValue, out OTToken out1, out OTToken out2)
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
		_valueTokens = tokens.ConvertAll((OTToken oTToken) => oTToken.Text).ToArray();
		_value = ParseValue(_valueTokens, out var quoted);
		if (updatePreferQuotedValue)
		{
			PreferQuotedValue = quoted;
		}
	}

	/// <summary>
	/// Parses a value from the specified tokens.
	/// </summary>
	private static string ParseValue(IEnumerable<string> tokens, out bool quoted)
	{
		quoted = false;
		StringBuilder ret = new StringBuilder();
		string prevToken = null;
		foreach (string t in tokens)
		{
			if (t.IsQuoted())
			{
				ret.Append(StringTools.DeformatString(t));
				quoted = true;
			}
			else if (!t.IsInsignificant())
			{
				ret.Append(t);
			}
			else if (prevToken != null && !prevToken.IsQuoted() && !prevToken.IsInsignificant())
			{
				ret.Append(' ');
			}
			prevToken = t;
		}
		return ret.ToString();
	}
}
