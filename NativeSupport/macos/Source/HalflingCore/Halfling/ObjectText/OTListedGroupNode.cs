using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTGroupNode OTNode contained by a OTListNode OTNode.
/// </summary>
public class OTListedGroupNode : OTGroupNodeEx, IOTListedNodeEx, IOTListedNode, IOTNode, IOTNodeEx
{
	private string _insignificant1;

	private string _terminator;

	/// <summary>
	/// Gets the OTListNode that contains this OTListedGroupNode.
	/// </summary>
	public new OTListNode? Parent { get; private set; }

	/// <summary>
	/// Gets or sets whether this OTNode has a terminating comma or semicolon.
	/// </summary>
	bool IOTListedNodeEx.HasTerminator
	{
		get
		{
			return HasTerminator;
		}
		set
		{
			HasTerminator = value;
		}
	}

	/// <summary>
	/// Gets or sets whether this OTNode has a terminating comma or semicolon.
	/// </summary>
	internal bool HasTerminator
	{
		get
		{
			return _terminator != "";
		}
		set
		{
			if (value != (_terminator != ""))
			{
				_terminator = (value ? "," : "");
			}
		}
	}

	/// <summary>
	/// Parses a new OTListedGroupNode.
	/// </summary>
	/// <param name="parent">The parent OTListNode of this OTListedGroupNode.</param>
	/// <param name="colon">Optional initial colon specifying an inheritance list.</param>
	/// <param name="inheritanceList">Optional inheritance list.</param>
	/// <param name="beginBrace">Bracket marking the beginning of the body.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="out1">Insignificant text before next significant token, or null if none was read.</param>
	/// <param name="out2">Next significant token, or null if none was read.</param>
	internal OTListedGroupNode(OTListNode parent, LineCharPosition filePos, OTToken colon, OTInheritanceListNode inheritanceList, OTToken beginBrace, OTTokenizer tok, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos, colon, inheritanceList, beginBrace, tok)
	{
		Parent = parent;
		OTToken t = tok.Read();
		OTToken t2;
		if (t.IsInsignificant())
		{
			t2 = t;
			t = tok.Read();
		}
		else
		{
			t2 = OTToken.Empty;
		}
		if (t.Text == "," || t.Text == ";")
		{
			out1 = null;
			out2 = null;
			_insignificant1 = t2.Text;
			_terminator = t.Text;
		}
		else
		{
			out1 = t2;
			out2 = t;
			_insignificant1 = "";
			_terminator = "";
		}
	}

	/// <summary>
	/// Gets the text that defines this OTListedGroupNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return base.GetDefiningText() + _insignificant1 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTListedGroupNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return base.GetSignificantText() + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTListedGroupNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		base.WriteTo(writer);
		writer.Write(_insignificant1);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTListedGroupNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		base.Format(formatter);
		formatter.Format(this, ref _insignificant1, ref _terminator);
		if (_insignificant1 == null || !string.IsNullOrWhiteSpace(_insignificant1))
		{
			throw new InvalidOperationException("insignificant1 must only contain whitespace characters.");
		}
		if (_terminator == null || (_terminator != ";" && _terminator != "," && _terminator != ""))
		{
			throw new InvalidOperationException("terminator must be a semicolon, a comma, or an empty string");
		}
	}

	/// <summary>
	/// Sets the parent of this OTListedGroupNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTListNode)parent;
	}
}
