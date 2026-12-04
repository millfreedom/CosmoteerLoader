using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTGroupNode OTNode contained by a OTGroupNode OTNode.
/// </summary>
public class OTGroupedGroupNode : OTGroupNodeEx, IOTGroupedNodeEx, IOTGroupedNode, IOTNode, IOTNodeEx
{
	private string _name;

	private string _insignificant1;

	private string _equals;

	private string _insignificant2;

	private string _insignificant3;

	private string _terminator;

	/// <summary>
	/// Gets or sets the name of this OTGroupedGroupNode.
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
	/// Gets the OTGroupNode that contains this OTGroupedGroupNode.
	/// </summary>
	public new OTGroupNode? Parent { get; private set; }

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
	/// Called when this OTGroupedGroupNode's name has changed.
	/// </summary>
	public event EventHandler<EventArgs>? NameChanged;

	/// <summary>
	/// Parses a new OTGroupedGroupNode.
	/// </summary>
	/// <param name="parent">The parent OTGroupNode of this OTGroupedGroupNode.</param>
	/// <param name="colon">Optional initial colon specifying an inheritance list.</param>
	/// <param name="inheritanceList">Optional inheritance list.</param>
	/// <param name="beginBracket">Bracket marking the beginning of the body.</param>
	/// <param name="tok">Stream of input tokens.</param>
	/// <param name="out1">Insignificant text before next significant token, or null if none was read.</param>
	/// <param name="out2">Next significant token, or null if none was read.</param>
	internal OTGroupedGroupNode(OTGroupNode parent, LineCharPosition filePos, OTToken name, OTToken insignificant1, OTToken equals, OTToken insignificant2, OTToken colon, OTInheritanceListNode inheritanceList, OTToken beginBracket, OTTokenizer tok, out OTToken? out1, out OTToken? out2)
		: base(parent, filePos, colon, inheritanceList, beginBracket, tok)
	{
		Parent = parent;
		_name = name.Text;
		_insignificant1 = insignificant1.Text;
		_equals = equals.Text;
		_insignificant2 = insignificant2.Text;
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
		if (t.Text == ";" || t.Text == ",")
		{
			out1 = null;
			out2 = null;
			_insignificant3 = t2.Text;
			_terminator = t.Text;
		}
		else
		{
			out1 = t2;
			out2 = t;
			_insignificant3 = "";
			_terminator = "";
		}
	}

	/// <summary>
	/// Gets the text that defines this OTGroupedGroupNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return _name + _insignificant1 + _equals + _insignificant2 + base.GetDefiningText() + _insignificant3 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTGroupedGroupNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _name + _equals + base.GetSignificantText() + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTGroupedGroupNode to the specified TextWriter.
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
		base.WriteTo(writer);
		writer.Write(_insignificant3);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTGroupedGroupNode using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		base.Format(formatter);
		formatter.Format(this, ref _insignificant1, ref _equals, ref _insignificant2, ref _insignificant3, ref _terminator);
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
		if (_terminator == null || (_terminator != ";" && _terminator != "," && _terminator != ""))
		{
			throw new InvalidOperationException("terminator must be a semicolon, a comma, or an empty string");
		}
	}

	/// <summary>
	/// Sets the parent of this OTGroupedGroupNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTGroupNode)parent;
	}
}
