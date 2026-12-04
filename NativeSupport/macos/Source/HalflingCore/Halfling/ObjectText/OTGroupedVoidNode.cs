using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// A OTVoidNode OTNode contained by a OTGroupNode OTNode.
/// </summary>
public class OTGroupedVoidNode : OTVoidNode, IOTGroupedNodeEx, IOTGroupedNode, IOTNode, IOTNodeEx
{
	private string _name;

	private string _insignificant1;

	private string _terminator;

	/// <summary>
	/// Gets the OTGroupNode that contains this OTGroupedVoidNode.
	/// </summary>
	public new OTGroupNode? Parent { get; private set; }

	/// <summary>
	/// Gets or sets the name of this OTGroupedVoidNode.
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
	/// Invoked when this OTGroupedVoidNode's name has changed.
	/// </summary>
	public event EventHandler<EventArgs>? NameChanged;

	/// <summary>
	/// Parses a new OTGroupedVoidNode.
	/// </summary>
	/// <param name="parent">The parent OTGroupNode of this OTGroupedVoidNode.</param>
	/// <param name="name">Name token of this dummy.</param>
	/// <param name="insignificant1">Insignificant text between name token and semicolon.</param>
	/// <param name="optionalTerminator">Optional semicolon.</param>
	internal OTGroupedVoidNode(OTGroupNode parent, LineCharPosition filePos, OTToken name, OTToken insignificant1, OTToken optionalTerminator)
		: base(parent, filePos)
	{
		Parent = parent;
		_name = name.Text;
		_insignificant1 = insignificant1.Text;
		_terminator = optionalTerminator.Text;
	}

	/// <summary>
	/// Gets the text that defines this OTGroupedVoidNode.
	/// </summary>
	public override string GetDefiningText()
	{
		return _name + _insignificant1 + _terminator;
	}

	/// <summary>
	/// Gets text that defines this OTGroupedVoidNode excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _name + _terminator;
	}

	/// <summary>
	/// Writes the text that defines this OTGroupedVoidNode to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_name);
		writer.Write(_insignificant1);
		writer.Write(_terminator);
	}

	/// <summary>
	/// Formats this OTGroupedVoidNode using the specified formatter.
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
	/// Sets the parent of this OTGroupedVoidNode.
	/// </summary>
	internal override void SetParent(OTParentNode? parent)
	{
		base.SetParent(parent);
		Parent = (OTGroupNode)parent;
	}
}
