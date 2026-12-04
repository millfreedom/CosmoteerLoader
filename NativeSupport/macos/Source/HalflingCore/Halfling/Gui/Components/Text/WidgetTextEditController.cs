using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Halfling.Graphics.Text;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that allows the user to type text.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTextEditController : WidgetComponent
{
	private TextSelectionProvider p_selectionProvider;
	private (string Text, CaretLocation Start, CaretLocation End)? _beforeComposition;
	private string? _compositionPreview;

	/// <summary>
	/// Gets or sets the TextSelectionProvider that tracks the range of selected text.
	/// </summary>
	public TextSelectionProvider SelectionProvider
	{
		get
		{
			return p_selectionProvider;
		}
		[MemberNotNull("p_selectionProvider")]
		set
		{
			p_selectionProvider = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the CharFilter used to filter out or modify unwanted typed characters.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public CharFilter? CharFilter { get; set; }

	/// <summary>
	/// Invoked when a character is typed while this component is active.
	/// This will be invoked even for characters that would otherwise be filtered out with CharFilter.
	/// </summary>
	public event EventHandler<char>? CharacterTyped;

	/// <summary>
	/// Creates a new WidgetTextEditController that edits the text of the specified TextSelectionProvider.
	/// </summary>
	public WidgetTextEditController(TextSelectionProvider selectionProvider)
	{
		if (selectionProvider == null)
		{
			throw new ArgumentNullException("selectionProvider");
		}
		SelectionProvider = selectionProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextEditController.
	/// </summary>
	public void CopySettingsFrom(WidgetTextEditController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CharFilter = other.CharFilter;
	}

	/// <summary>
	/// Inserts the specified text at the current caret location or replacing the current selection.
	/// Characters in the specified string will be filtered according to the CharFilter property.
	/// </summary>
	public void InsertText(string text)
	{
		if (CharFilter != null)
		{
			StringBuilder sb = new StringBuilder(text.Length);
			for (int i = 0; i < text.Length; i++)
			{
				char c = CharFilter(text[i]);
				if (c != '\0')
				{
					sb.Append(c);
				}
			}
			text = sb.ToString();
		}
		SelectionProvider.ReplaceSelectedText(text);
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.BeforeFrameInput += HandleTypedInput;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.BeforeFrameInput -= HandleTypedInput;
		EndComposition();
	}

	/// <summary>
	/// Handles any typed input from the user.
	/// </summary>
	private void HandleTypedInput(object? sender, EventArgs eventArgs)
	{
		while (App.Keyboard.TypedCharacterCount > 0)
		{
			TypedChar typedChar = App.Keyboard.DequeueTypedChar();
			if (typedChar.Composition is { } composition)
			{
				UpdateComposition(composition);
				continue;
			}
			if (typedChar.CursorOffset > 0)
			{
				for (int i = 0; i < typedChar.CursorOffset; i++)
				{
					SelectionProvider.MoveCaretRight();
				}
			}
			else if (typedChar.CursorOffset < 0)
			{
				for (int i2 = 0; i2 > typedChar.CursorOffset; i2--)
				{
					SelectionProvider.MoveCaretLeft();
				}
			}
			char? character = typedChar.Character;
			if (!character.HasValue)
			{
				continue;
			}
			char c = character.GetValueOrDefault();
			CharacterTyped?.Invoke(this, c);
			switch (c)
			{
			case '\b':
				SelectionProvider.DeleteTextAtSelection(deleteForward: false);
				continue;
			case '\u0010':
				SelectionProvider.DeleteTextAtSelection(deleteForward: true);
				continue;
			}
			c = CharFilter?.Invoke(c) ?? c;
			if (!char.IsControl(c) || c == '\n')
			{
				SelectionProvider.ReplaceSelectedText(c.ToString(CultureInfo.CurrentCulture));
			}
		}
	}

	private void UpdateComposition(ImeComposition composition)
	{
		int caret = Math.Clamp(composition.CaretIndex, 0, composition.Text.Length);
		string markedText = FilterComposition(composition.Text, ref caret);
		if (markedText.Length == 0)
		{
			EndComposition();
			return;
		}

		TextSelectionProvider selection = SelectionProvider;
		string currentText = selection.TextProvider.Text;
		if (_beforeComposition == null || currentText != _compositionPreview)
			_beforeComposition = (currentText, selection.SelectionStart, selection.SelectionEnd);

		var (originalText, originalStart, originalEnd) = _beforeComposition.Value;
		int start = Math.Min(originalStart.NextCharIndex, originalEnd.NextCharIndex);
		int end = Math.Max(originalStart.NextCharIndex, originalEnd.NextCharIndex);
		_compositionPreview = string.Concat(originalText.AsSpan(0, start), markedText, originalText.AsSpan(end));
		selection.TextProvider.Text = _compositionPreview;
		if (_beforeComposition != null)
		{
			_compositionPreview = selection.TextProvider.Text;
			selection.CaretLocation = new CaretLocation(start + caret, CaretLocation.CharSide.Left);
		}
	}

	private string FilterComposition(string text, ref int caret)
	{
		var filtered = new StringBuilder(text.Length);
		int filteredCaret = 0;
		for (int i = 0; i < text.Length; i++)
		{
			char character = CharFilter?.Invoke(text[i]) ?? text[i];
			if (!char.IsControl(character) || character == '\n')
			{
				filtered.Append(character);
				if (i < caret)
					filteredCaret++;
			}
		}
		caret = filteredCaret;
		return filtered.ToString();
	}

	private void EndComposition()
	{
		var original = _beforeComposition;
		string? preview = _compositionPreview;
		_beforeComposition = null;
		_compositionPreview = null;
		if (original is { } state && SelectionProvider.TextProvider.Text == preview)
		{
			SelectionProvider.TextProvider.Text = state.Text;
			SelectionProvider.SetSelectionRange(state.Start, state.End);
		}
	}
}
