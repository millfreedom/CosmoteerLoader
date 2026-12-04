using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Halfling.Events;
using Halfling.Graphics.Text;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// Provides a modifiable character selection range.
/// </summary>
public class TextSelectionProvider
{
	private CaretLocation _selectionStart;

	private CaretLocation _selectionEnd;

	private IModifiableTextProvider p_textProvider;

	/// <summary>
	/// Gets or sets the IModifiableTextProvider object used to determine what text is being selected.
	/// </summary>
	public IModifiableTextProvider TextProvider
	{
		get
		{
			return p_textProvider;
		}
		[MemberNotNull("p_textProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_textProvider)
			{
				if (p_textProvider != null)
				{
					WeakEventHandler.Unsubscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnTextChanged);
				}
				p_textProvider = value;
				WeakEventHandler.Subscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnTextChanged);
				OnTextChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the starting location of the range of selected characters.
	/// </summary>
	public CaretLocation SelectionStart
	{
		get
		{
			return _selectionStart;
		}
		set
		{
			value = ClampCaretLoc(value);
			if (value != _selectionStart)
			{
				_selectionStart = value;
				SelectionChanged?.Invoke(this, new TextSelectionEventArgs(_selectionStart, _selectionEnd));
			}
		}
	}

	/// <summary>
	/// Gets or sets the ending location of the range of selected characters.
	/// </summary>
	public CaretLocation SelectionEnd
	{
		get
		{
			return _selectionEnd;
		}
		set
		{
			value = ClampCaretLoc(value);
			if (value != _selectionEnd)
			{
				_selectionEnd = value;
				SelectionChanged?.Invoke(this, new TextSelectionEventArgs(_selectionStart, _selectionEnd));
			}
		}
	}

	/// <summary>
	/// Gets whether a range of characters is currently selected.
	/// </summary>
	public bool HasSelectedRange => _selectionStart.NextCharIndex != _selectionEnd.NextCharIndex;

	/// <summary>
	/// Gets or sets the single selected caret location as opposed to a range of characters.
	/// An exception will be thrown if getting the caret location and a range of characters is selected.
	/// </summary>
	public CaretLocation CaretLocation
	{
		get
		{
			if (!HasCaretLocation)
			{
				throw new InvalidOperationException("A single caret location has not been selected.");
			}
			return _selectionStart;
		}
		set
		{
			SetSelectionRange(value, value);
		}
	}

	/// <summary>
	/// Gets whether a single caret location has been selected as opposed to a range of characters.
	/// </summary>
	public bool HasCaretLocation => _selectionStart == _selectionEnd;

	/// <summary>
	/// Invoked when the selected range of text has changed.
	/// </summary>
	public event EventHandler<TextSelectionEventArgs>? SelectionChanged;

	/// <summary>
	/// Creates a new TextSelectionProvider that allows selection of text from the specified IModifiableTextProvider.
	/// </summary>
	public TextSelectionProvider(IModifiableTextProvider textProvider)
	{
		if (textProvider == null)
		{
			throw new ArgumentNullException("textProvider");
		}
		TextProvider = textProvider;
	}

	/// <summary>
	/// Sets the range of selected text.
	/// </summary>
	public void SetSelectionRange(CaretLocation start, CaretLocation end)
	{
		start = ClampCaretLoc(start);
		end = ClampCaretLoc(end);
		if (start != _selectionStart || end != _selectionEnd)
		{
			_selectionStart = start;
			_selectionEnd = end;
			SelectionChanged?.Invoke(this, new TextSelectionEventArgs(_selectionStart, _selectionEnd));
		}
	}

	/// <summary>
	/// Sets the range of selected text to be all of the text.
	/// </summary>
	public void SelectAll()
	{
		int endIndex = TextProvider.Text.Length - 1;
		SetSelectionRange(new CaretLocation(0, CaretLocation.CharSide.Left), new CaretLocation(endIndex, CaretLocation.CharSide.Right));
	}

	/// <summary>
	/// Sets the range of selected text.
	/// </summary>
	public void SetSelectionRange(int lowIndex, int highIndex)
	{
		SetSelectionRange(new CaretLocation(lowIndex, CaretLocation.CharSide.Left), new CaretLocation(highIndex, CaretLocation.CharSide.Right));
	}

	/// <summary>
	/// Sets the current caret position to the start of the text.
	/// </summary>
	public void PutCaretAtStartOfText()
	{
		CaretLocation = new CaretLocation(0, CaretLocation.CharSide.Left);
	}

	/// <summary>
	/// Sets the current caret position to the end of the text.
	/// </summary>
	public void PutCaretAtEndOfText()
	{
		int index = TextProvider.Text.Length - 1;
		CaretLocation = new CaretLocation(index, CaretLocation.CharSide.Right);
	}

	/// <summary>
	/// Moves the selection caret one to the left.
	/// </summary>
	public void MoveCaretLeft(bool expandSelection = false)
	{
		CaretLocation caretLoc = SelectionEnd;
		if (caretLoc.Side == CaretLocation.CharSide.Right)
		{
			caretLoc.Side = CaretLocation.CharSide.Left;
		}
		else
		{
			caretLoc.Index--;
		}
		if (expandSelection)
		{
			SelectionEnd = caretLoc;
		}
		else
		{
			CaretLocation = caretLoc;
		}
	}

	/// <summary>
	/// Moves the selection caret one to the right.
	/// </summary>
	public void MoveCaretRight(bool expandSelection = false)
	{
		CaretLocation caretLoc = SelectionEnd;
		caretLoc.Index++;
		if (expandSelection)
		{
			SelectionEnd = caretLoc;
		}
		else
		{
			CaretLocation = caretLoc;
		}
	}

	/// <summary>
	/// Attempts to output the index range of the selected characters.
	/// </summary>
	public bool TryGetSelectedCharacterRange(out int lowIndex, out int highIndex)
	{
		int startNext = _selectionStart.NextCharIndex;
		int endNext = _selectionEnd.NextCharIndex;
		if (startNext < endNext)
		{
			lowIndex = startNext;
			highIndex = endNext - 1;
			return true;
		}
		if (startNext > endNext)
		{
			lowIndex = endNext;
			highIndex = startNext - 1;
			return true;
		}
		lowIndex = -1;
		highIndex = -1;
		return false;
	}

	/// <summary>
	/// Returns a string containing the currently-selected range of text, or null if a range of text is not selected.
	/// </summary>
	public string? GetSelectedText()
	{
		if (TryGetSelectedCharacterRange(out var lowIndex, out var highIndex))
		{
			return TextProvider.Text.Substring(lowIndex, highIndex - lowIndex + 1);
		}
		return null;
	}

	/// <summary>
	/// Replaces the currently-selected text with the specified text and places the caret at the end of the new text.
	/// </summary>
	public void ReplaceSelectedText(string newText)
	{
		if (newText == null)
		{
			throw new ArgumentNullException("newText");
		}
		if (TryGetSelectedCharacterRange(out var lowIndex, out var highIndex))
		{
			StringBuilder sb = new StringBuilder(TextProvider.Text);
			sb.Remove(lowIndex, highIndex - lowIndex + 1);
			sb.Insert(lowIndex, newText);
			TextProvider.Text = sb.ToString();
			int newIndex = Mathx.Min(lowIndex + newText.Length, TextProvider.Text.Length);
			CaretLocation = new CaretLocation(newIndex, CaretLocation.CharSide.Left);
		}
		else if (HasCaretLocation)
		{
			int index = CaretLocation.NextCharIndex;
			TextProvider.Text = TextProvider.Text.Insert(index, newText);
			int newIndex2 = Mathx.Min(index + newText.Length, TextProvider.Text.Length);
			CaretLocation = new CaretLocation(newIndex2, CaretLocation.CharSide.Left);
		}
	}

	/// <summary>
	/// Deletes the selected text, or the character immediately before the caret if no text is selected.
	/// </summary>
	/// <param name="deleteForward">If true and no text is selected, then deletes the character immediately after the caret instead of the one before.</param>
	public void DeleteTextAtSelection(bool deleteForward)
	{
		if (TryGetSelectedCharacterRange(out var lowIndex, out var highIndex))
		{
			TextProvider.Text = TextProvider.Text.Remove(lowIndex, highIndex - lowIndex + 1);
			CaretLocation = new CaretLocation(lowIndex, CaretLocation.CharSide.Left);
		}
		else if (HasCaretLocation)
		{
			lowIndex = (deleteForward ? CaretLocation.NextCharIndex : CaretLocation.PrevCharIndex);
			highIndex = lowIndex;
			if (lowIndex >= 0 && highIndex < TextProvider.Text.Length)
			{
				TextProvider.Text = TextProvider.Text.Remove(lowIndex, highIndex - lowIndex + 1);
			}
			CaretLocation = new CaretLocation(lowIndex, CaretLocation.CharSide.Left);
		}
	}

	/// <summary>
	/// Expands the specified range of characters to include the entire words that the carets are touching.
	/// </summary>
	public void ExpandToWholeWord(ref CaretLocation start, ref CaretLocation end)
	{
		string text = TextProvider.Text;
		if (start.NextCharIndex <= end.NextCharIndex)
		{
			int startIndex = start.NextCharIndex;
			while (startIndex > 0 && !char.IsWhiteSpace(text[startIndex - 1]))
			{
				startIndex--;
			}
			int endIndex;
			for (endIndex = end.PrevCharIndex; endIndex < text.Length - 1 && !char.IsWhiteSpace(text[endIndex + 1]); endIndex++)
			{
			}
			start = new CaretLocation(startIndex, CaretLocation.CharSide.Left);
			end = new CaretLocation(endIndex, CaretLocation.CharSide.Right);
		}
		else
		{
			int startIndex2 = end.NextCharIndex;
			while (startIndex2 > 0 && !char.IsWhiteSpace(text[startIndex2 - 1]))
			{
				startIndex2--;
			}
			int i;
			for (i = start.PrevCharIndex; i < text.Length - 1 && !char.IsWhiteSpace(text[i + 1]); i++)
			{
			}
			start = new CaretLocation(i, CaretLocation.CharSide.Right);
			end = new CaretLocation(startIndex2, CaretLocation.CharSide.Left);
		}
	}

	/// <summary>
	/// Called when the text has been changed.
	/// </summary>
	private void OnTextChanged(object? sender, ValueChangedEventArgs<string>? e)
	{
		ClampSelection();
	}

	/// <summary>
	/// Clamps the range of selected characters to the current length of the text.
	/// </summary>
	private void ClampSelection()
	{
		SetSelectionRange(_selectionStart, _selectionEnd);
	}

	/// <summary>
	/// Returns the specified CaretLocation clamped within the bounds of the text.
	/// </summary>
	private CaretLocation ClampCaretLoc(CaretLocation caretLoc)
	{
		if (caretLoc.Index < 0)
		{
			caretLoc = new CaretLocation(0, CaretLocation.CharSide.Left);
		}
		else if (TextProvider.Text.EndsWith("\n", StringComparison.Ordinal))
		{
			if (caretLoc.Index > TextProvider.Text.Length)
			{
				caretLoc = new CaretLocation(TextProvider.Text.Length, CaretLocation.CharSide.Right);
			}
		}
		else if (TextProvider.Text.Length == 0)
		{
			caretLoc = new CaretLocation(0, CaretLocation.CharSide.Left);
		}
		else if (caretLoc.Index >= TextProvider.Text.Length)
		{
			caretLoc = new CaretLocation(TextProvider.Text.Length - 1, CaretLocation.CharSide.Right);
		}
		return caretLoc;
	}
}
