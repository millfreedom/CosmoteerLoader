namespace Halfling.Input;

/// <summary>
/// Contains a character and any related information as typed by the user.
/// </summary>
/// <param name="Character">The character that was typed, or null if there is only a cursor offset.</param>
/// <param name="CursorOffset">The movement to be applied to the text input cursor, if any. This should be applied before the character is inserted.</param>
public record struct TypedChar(char? Character, int CursorOffset)
{
	/// <summary>
	/// A replacement for the current uncommitted text, or null for ordinary typed input.
	/// </summary>
	public ImeComposition? Composition { get; init; }
}

/// <summary>
/// A snapshot of the marked text and its UTF-16 caret index. Empty text ends the preview.
/// </summary>
public readonly record struct ImeComposition(string Text, int CaretIndex);
