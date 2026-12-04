using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTVoidNode OTNode contained by a OTListNode node.
/// </summary>
public class OTListedVoidNode : OTVoidNode, IOTListedNodeEx, IOTListedNode, IOTNode, IOTNodeEx
{
	private readonly string _questionMark;

	private string _insignificant1;

	private string _terminator;

	/// <summary>
	/// Gets the OTListNode that contains this OTListedVoidNode.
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
	/// Parses a new OTListedVoidNode.
	/// </summary>
	/// <param name="parent">The parent OTListNode of this OTListedVoidNode.</param>
	/// <param name="questionMark">Question mark token.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="out1">Insignificant text before parent list's end-bracket, or null if no end-bracket was read.</param>
	/// <param name="out2">OTParentNode list's end-bracket, or null if none was read.</param>
	internal OTListedVoidNode(OTListNode parent, LineCharPosition filePos, OTToken questionMark, OTTokenizer tok, StopRule parentStop, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos)
	{
		Parent = parent;
		_questionMark = questionMark.Text;
		OTToken t = tok.Read();
		OTToken t2;
		OTToken t3;
		if (t.IsInsignificant())
		{
			t2 = t;
			t3 = tok.Read();
			if (t3.Text != ";" && t3.Text != "," && !t3.IsEndOfFile && !parentStop(t3) && !t3.IsUnsuppressedNewLine())
			{
				throw new OTParseException(t, FileRoot?.FilePath);
			}
		}
		else
		{
			t2 = OTToken.Empty;
			t3 = t;
		}
		if (parentStop(t3))
		{
			out1 = t2;
			out2 = t3;
			_insignificant1 = "";
			_terminator = "";
		}
		else if (t3.IsEndOfFile || t3.IsUnsuppressedNewLine())
		{
			out1 = t2;
			out2 = null;
			_insignificant1 = "";
			_terminator = "";
		}
		else
		{
			out1 = null;
			out2 = null;
			_insignificant1 = t2.Text;
			_terminator = t3.Text;
		}
	}

	/// <summary>
	/// Gets the text which defines this OTListedVoidNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return _questionMark + _insignificant1 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTListedVoidNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _questionMark + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTListedVoidNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_questionMark);
		writer.Write(_insignificant1);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTListedVoidNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		formatter.Format(this, ref _insignificant1, ref _terminator);
		if (_insignificant1 == null || !string.IsNullOrWhiteSpace(_insignificant1))
		{
			throw new InvalidOperationException("insignificant1 must only contain whitespace characters.");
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
	/// Sets the parent of this OTListedVoidNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTListNode)parent;
	}
}
