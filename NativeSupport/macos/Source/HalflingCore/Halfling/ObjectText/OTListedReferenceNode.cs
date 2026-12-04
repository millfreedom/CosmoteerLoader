using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTReferenceNode OTNode contained by a OTListNode OTNode.
/// </summary>
public class OTListedReferenceNode : OTReferenceNode, IOTListedNodeEx, IOTListedNode, IOTNode, IOTNodeEx
{
	private readonly string _ampersand;

	private string _insignificant1;

	private string _insignificant2;

	private string _terminator;

	/// <summary>
	/// Gets the OTListNode that contains this OTListedReferenceNode.
	/// </summary>
	public new OTListNode? Parent { get; private set; }

	/// <summary>
	/// Gets or sets whether this OTListedReferenceNode has a terminating comma.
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
	/// Gets or sets whether this OTListedReferenceNode has a terminating comma.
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
	/// Parses a new OTListedReferenceNode.
	/// </summary>
	/// <param name="parent">The parent OTListNode of this OTListedReferenceNode.</param>
	/// <param name="ampersand">Ampersand token.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="out1">Whitespace before parent list's end-bracket, or null if no end-bracket was read.</param>
	/// <param name="out2">OTParentNode list's end-bracket, or null if none was read.</param>
	internal OTListedReferenceNode(OTListNode parent, LineCharPosition filePos, OTToken ampersand, OTTokenizer tok, StopRule parentStop, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos)
	{
		Parent = parent;
		_ampersand = ampersand.Text;
		OTToken t = tok.Read();
		OTToken t2;
		OTToken t3;
		if (t.IsInsignificant())
		{
			_insignificant1 = t.Text;
			Parse(tok.Read(), tok, parentStop, out t2, out t3);
		}
		else
		{
			_insignificant1 = "";
			Parse(t, tok, parentStop, out t2, out t3);
		}
		if (parentStop(t3))
		{
			out1 = t2;
			out2 = t3;
			_insignificant2 = "";
			_terminator = "";
		}
		else if (t2.IsEndOfFile || t2.IsUnsuppressedNewLine())
		{
			out1 = t2;
			out2 = null;
			_insignificant2 = "";
			_terminator = "";
		}
		else
		{
			out1 = null;
			out2 = null;
			_insignificant2 = t2.Text;
			_terminator = t3.Text;
		}
	}

	/// <summary>
	/// Gets the text that defines this OTListedReferenceNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return _ampersand + _insignificant1 + base.GetDefiningText() + _insignificant2 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTListedReferenceNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _ampersand + base.GetSignificantText() + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTListedReferenceNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_ampersand);
		writer.Write(_insignificant1);
		base.WriteTo(writer);
		writer.Write(_insignificant2);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTListedReferenceNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		formatter.Format(this, ref _insignificant1, ref _insignificant2, ref _terminator);
		if (_insignificant1 == null || !string.IsNullOrWhiteSpace(_insignificant1))
		{
			throw new InvalidOperationException("insignificant1 must only contain whitespace characters.");
		}
		if (_insignificant2 == null || !string.IsNullOrWhiteSpace(_insignificant2))
		{
			throw new InvalidOperationException("insignificant2 must only contain whitespace characters.");
		}
		if (_terminator == null || (_terminator != ";" && _terminator != "," && _terminator != ""))
		{
			throw new InvalidOperationException("terminator must be a semicolon, a comma, or an empty string");
		}
		if (!HasTerminator && !IsLastLocalNodeInParent && !HasTerminatingWhitespace)
		{
			throw new InvalidOperationException("Terminator not specified but was required.");
		}
	}

	/// <summary>
	/// Sets the parent of this OTListedReferenceNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTListNode)parent;
	}
}
