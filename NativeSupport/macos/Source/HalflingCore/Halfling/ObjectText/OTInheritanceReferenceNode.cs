using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTReferenceNode node contained by an OTInheritanceListNode.
/// </summary>
public class OTInheritanceReferenceNode : OTReferenceNode
{
	private string _insignificant1;

	private string _terminator;

	/// <summary>
	/// Gets the OTInheritanceListNode that contains this OTInheritanceReferenceNode.
	/// </summary>
	public new OTInheritanceListNode Parent { get; }

	/// <summary>
	/// Gets whether this OTInheritanceReferenceNode has a terminating comma or semicolon.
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
	/// Parses a new OTInheritanceReferenceNode.
	/// </summary>
	/// <param name="parent">The parent OTListNode of this OTInheritanceReferenceNode.</param>
	/// <param name="init">Initial value token of this field.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="out1">Insignificant text before parent list's stop token, or null if no stop token was read.</param>
	/// <param name="out2">OTParentNode list's end-bracket, or null if none was read.</param>
	internal OTInheritanceReferenceNode(OTInheritanceListNode parent, LineCharPosition filePos, OTToken init, OTTokenizer tok, StopRule parentStop, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos)
	{
		Parent = parent;
		Parse(init, tok, parentStop, out var t1, out var t2);
		if (parentStop(t2))
		{
			out1 = t1;
			out2 = t2;
			_insignificant1 = "";
			_terminator = "";
		}
		else if (t2.IsEndOfFile || t2.IsUnsuppressedNewLine())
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
			_insignificant1 = t1.Text;
			_terminator = t2.Text;
		}
	}

	/// <summary>
	/// Gets the text that defines this OTInheritanceReferenceNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return base.GetDefiningText() + _insignificant1 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTInheritanceReferenceNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return base.GetSignificantText() + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTInheritanceReferenceNode to the specified TextWriter.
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
	/// Formats this OTInheritanceReferenceNode using the specified formatter.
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
	/// Returns the OTParentNode to which the reference is relative.
	/// </summary>
	protected override OTParentNode? GetFindRoot()
	{
		return Parent.Parent?.Parent;
	}

	/// <summary>
	/// Can be overridden in derived classes to modify the output inheritance context.
	/// </summary>
	protected override void ModifyOutputContext(IOTNode targetNode, ref OTContext? context)
	{
		OTContext.RecordInheritance(context, targetNode, Parent.Parent, out context);
	}
}
