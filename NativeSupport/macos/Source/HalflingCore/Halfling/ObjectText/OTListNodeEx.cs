using System;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// Extends the OTListNode class to support more features which can be inherited.
/// </summary>
public abstract class OTListNodeEx : OTListNode
{
	private string _colon;

	private readonly OTInheritanceListNode _inheritanceList;

	private readonly string _beginBracket;

	private string _insignificant1;

	private readonly string _endBracket;

	/// <summary>
	/// Gets the OTListNode of references which defines the Lists that this List inherits.
	/// </summary>
	public OTInheritanceListNode InheritanceList => _inheritanceList;

	/// <summary>
	/// Parses a new OTListNodeEx.
	/// </summary>
	/// <param name="parent">The parent of this OTListNodeEx.</param>
	/// <param name="colon">Optional initial colon specifying an inheritance list.</param>
	/// <param name="inheritanceList">Optional inheritance list.</param>
	/// <param name="beginBracket">Bracket marking the beginning of the body.</param>
	/// <param name="tok">Stream of input tokens.</param>
	internal OTListNodeEx(OTParentNode parent, LineCharPosition filePos, OTToken colon, OTInheritanceListNode inheritanceList, OTToken beginBracket, OTTokenizer tok)
		: base(parent, filePos)
	{
		_colon = colon.Text;
		_inheritanceList = inheritanceList;
		_beginBracket = beginBracket.Text;
		inheritanceList.SetParent(this);
		inheritanceList.LocalChildren.CountChanged += OnInheritanceListCountChanged;
		OTToken t = tok.Read();
		if (t.IsInsignificant())
		{
			_insignificant1 = t.Text;
			Parse(tok.Read(), tok, BodyStopRule, out var endBracketToken);
			_endBracket = endBracketToken.Text;
		}
		else
		{
			_insignificant1 = "";
			Parse(t, tok, BodyStopRule, out var endBracketToken2);
			_endBracket = endBracketToken2.Text;
		}
	}

	/// <summary>
	/// Gets the text that defines this OTListNodeEx.
	/// </summary>
	public override string GetDefiningText()
	{
		return _colon + _inheritanceList.GetDefiningText() + _beginBracket + _insignificant1 + base.GetDefiningText() + _endBracket;
	}

	/// <summary>
	/// Gets text that defines this OTListNodeEx excluding superfluous whitespace and comments.
	/// </summary>
	public override string GetSignificantText()
	{
		return _colon + _inheritanceList.GetSignificantText() + _beginBracket + base.GetSignificantText() + _endBracket;
	}

	/// <summary>
	/// Gets the text that defines the body of this OTListNodeEx.
	/// </summary>
	public sealed override string GetBodyText()
	{
		return _insignificant1 + base.GetBodyText();
	}

	/// <summary>
	/// Formats this OTListNodeEx using the specified formatter.
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		base.Format(formatter);
		_inheritanceList.Format(formatter);
		bool colon = _colon == ":";
		formatter.Format(this, ref colon, ref _insignificant1);
		if (!colon && _inheritanceList.Count == 0)
		{
			_colon = "";
		}
		else
		{
			_colon = ":";
		}
	}

	/// <summary>
	/// Writes the text that defines this OTListNodeEx to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_colon);
		_inheritanceList.WriteTo(writer);
		writer.Write(_beginBracket);
		writer.Write(_insignificant1);
		base.WriteTo(writer);
		writer.Write(_endBracket);
	}

	/// <summary>
	/// Appends the specified text to the initial insignificant body text.
	/// </summary>
	protected sealed override void AppendBodyInsignificant(string text)
	{
		_insignificant1 += text;
	}

	/// <summary>
	/// Gets the OTInheritanceListNode associated with this OTListNodeEx.
	/// </summary>
	protected sealed override OTInheritanceListNode GetInheritanceList()
	{
		return _inheritanceList;
	}

	/// <summary>
	/// Return whether we should stop reading the list body at the specified token.
	/// </summary>
	private static bool BodyStopRule(OTToken token)
	{
		return token.Text == "]";
	}

	/// <summary>
	/// Called when the number of children in the inheritance list changes.
	/// </summary>
	private void OnInheritanceListCountChanged(object? sender, EventArgs e)
	{
		if (_colon == "" && _inheritanceList.Count > 0)
		{
			_colon = ":";
		}
	}
}
