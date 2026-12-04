using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTReferenceNode OTNode contained by a OTGroupNode OTNode.
/// </summary>
public class OTGroupedReferenceNode : OTReferenceNode, IOTGroupedNodeEx, IOTGroupedNode, IOTNode, IOTNodeEx
{
	private string _name;

	private string _insignificant1;

	private readonly string _equals;

	private string _insignificant2;

	private readonly string _ampersand;

	private string _insignificant3;

	private string _insignificant4;

	private string _terminator;

	/// <summary>
	/// Gets the OTGroupNode that contains this OTGroupedReferenceNode.
	/// </summary>
	public new OTGroupNode? Parent { get; private set; }

	/// <summary>
	/// Gets or sets the name of this OTGroupedReferenceNode.
	/// </summary>
	public new string Name
	{
		get
		{
			return _name;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != _name)
			{
				if (!value.IsIdentifier())
				{
					throw new ArgumentException("The specified name '" + value + "' is not a valid identifier.");
				}
				Parent?.RenameChild(_name, value);
				_name = value;
				NameChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this OTNode has a terminating semicolon or comma.
	/// </summary>
	bool IOTGroupedNodeEx.HasTerminator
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
	/// Gets or sets whether this OTNode has a terminating semicolon or comma.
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
				_terminator = (value ? ";" : "");
			}
		}
	}

	/// <summary>
	/// Invoked when this OTGroupedReferenceNode's name has changed.
	/// </summary>
	public event EventHandler<EventArgs>? NameChanged;

	/// <summary>
	/// Parses a new OTGroupedReferenceNode.
	/// </summary>
	/// <param name="parent">The parent OTGroupNode of this OTGroupedReferenceNode</param>
	/// <param name="name">Name token of this OTGroupedReferenceNode.</param>
	/// <param name="insignificant1">Insignificant text between name token and equals sign.</param>
	/// <param name="equals">Equals sign token.</param>
	/// <param name="insignificant2">Insignificant text between equals sign and ampersand.</param>
	/// <param name="ampersand">Ampersand token.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="parentStop">OTParentNode's rule defining when to stop reading.</param>
	/// <param name="out1">Whitespace before parent group's end-brace, or null if no end-brace was read.</param>
	/// <param name="out2">OTParentNode group's end-brace, or null if none was read.</param>
	internal OTGroupedReferenceNode(OTGroupNode parent, LineCharPosition filePos, OTToken name, OTToken insignificant1, OTToken equals, OTToken insignificant2, OTToken ampersand, OTTokenizer tok, StopRule parentStop, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos)
	{
		Parent = parent;
		_name = name.Text;
		_insignificant1 = insignificant1.Text;
		_equals = equals.Text;
		_insignificant2 = insignificant2.Text;
		_ampersand = ampersand.Text;
		OTToken t = tok.Read();
		OTToken t2;
		OTToken t3;
		if (t.IsInsignificant())
		{
			_insignificant3 = t.Text;
			Parse(tok.Read(), tok, parentStop, out t2, out t3);
		}
		else
		{
			_insignificant3 = "";
			Parse(t, tok, parentStop, out t2, out t3);
		}
		if (parentStop(t3))
		{
			out1 = t2;
			out2 = t3;
			_insignificant4 = "";
			_terminator = "";
		}
		else if (t3.IsEndOfFile || t3.IsUnsuppressedNewLine())
		{
			out1 = t3;
			out2 = null;
			_insignificant4 = "";
			_terminator = "";
		}
		else
		{
			out1 = null;
			out2 = null;
			_insignificant4 = t2.Text;
			_terminator = t3.Text;
		}
	}

	/// <summary>
	/// Gets the text that defines this OTGroupedReferenceNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return _name + _insignificant1 + _equals + _insignificant2 + _ampersand + _insignificant3 + base.GetDefiningText() + _insignificant4 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTGroupedReferenceNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _name + _equals + _ampersand + base.GetDefiningText() + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTGroupedReferenceNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_name);
		writer.Write(_insignificant1);
		writer.Write(_equals);
		writer.Write(_insignificant2);
		writer.Write(_ampersand);
		writer.Write(_insignificant3);
		base.WriteTo(writer);
		writer.Write(_insignificant4);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTGroupedReferenceNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		formatter.Format(this, ref _insignificant1, ref _insignificant2, ref _insignificant3, ref _insignificant4, ref _terminator);
		if (_insignificant1 == null || !string.IsNullOrWhiteSpace(_insignificant1))
		{
			throw new InvalidOperationException("insignificant1 must only contain whitespace characters.");
		}
		if (_insignificant2 == null || !string.IsNullOrWhiteSpace(_insignificant2))
		{
			throw new InvalidOperationException("insignificant2 must only contain whitespace characters.");
		}
		if (_insignificant3 == null || !string.IsNullOrWhiteSpace(_insignificant3))
		{
			throw new InvalidOperationException("insignificant3 must only contain whitespace characters.");
		}
		if (_insignificant4 == null || !string.IsNullOrWhiteSpace(_insignificant4))
		{
			throw new InvalidOperationException("insignificant4 must only contain whitespace characters.");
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
	/// Sets the parent of this OTGroupedReferenceNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTGroupNode)parent;
	}
}
