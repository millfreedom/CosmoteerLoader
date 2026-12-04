using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Graphics;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that allows the user to position a text caret or select a range of text using the keyboard.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetKeyboardTextSelector : WidgetComponent, TextEditField.IInputFilterSuppressor
{
	private readonly Repeater _repeater = new Repeater(0.3f, 0.05f);

	private bool _suppressInputFiltering;

	private TextSelectionProvider p_selectionProvider;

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
	/// Gets or sets an optional WidgetTextRenderer that is used to determine where to place the selection caret when the up or down keys are pressed.
	/// </summary>
	public WidgetTextRenderer? TextRenderer { get; set; }

	/// <summary>
	/// Gets or sets whether the user can press and hold the key to generate repeated selection changes.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Holdable { get; set; } = true;

	/// <summary>
	/// Gets or sets the amount of time between the initial press of a key and the first repeated selection change.
	/// Has no effect if Holdable is false.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time HoldInitialRepeatInterval
	{
		get
		{
			return _repeater.InitialInterval;
		}
		set
		{
			_repeater.InitialInterval = value;
		}
	}

	/// <summary>
	/// Gets or sets the amount of time between each selection change while the user is holding a key.
	/// Has no effect if Holdable is false.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time HoldRepeatInterval
	{
		get
		{
			return _repeater.RepeatInterval;
		}
		set
		{
			_repeater.RepeatInterval = value;
		}
	}

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret to the previous text character.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? PrevKey { get; set; } = App.Keyboard.ViLeftArrow;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret to the next text character.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? NextKey { get; set; } = App.Keyboard.ViRightArrow;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret up one line of text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? UpKey { get; set; } = App.Keyboard.ViUpArrow;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret down one line of text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? DownKey { get; set; } = App.Keyboard.ViDownArrow;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret to the beginning of the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? BeginKey { get; set; } = App.Keyboard.ViHome;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to move the caret to the end of the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? EndKey { get; set; } = App.Keyboard.ViEnd;

	/// <summary>
	/// Gets or sets the IInputButton that can be pressed to select all of the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? SelectAllKey { get; set; } = App.Keyboard.CreateHotkey(Key.ViPlatformCmdCtrl, Key.ViA);

	/// <summary>
	/// Gets or sets the IInputButton that can be held to append text to the selection instead of replacing the selection.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? AppendSelectionKey { get; set; } = App.Keyboard.ViShift;

	/// <summary>
	/// Gets or sets whether text selection will be disabled while the OS input method editor is composing text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DisableDuringImeTextComposition { get; set; } = true;

	/// <summary>
	/// Gets whether input filtering should currently be suppressed.
	/// </summary>
	bool TextEditField.IInputFilterSuppressor.SuppressInputFiltering => _suppressInputFiltering;

	/// <summary>
	/// Creates a new WidgetKeyboardTextSelector that allows selection of text using the keyboard.
	/// </summary>
	/// <param name="textRenderer">An optional WidgetTextRenderer that is used to determine where to place the selection caret when the up or down keys are pressed.</param>
	public WidgetKeyboardTextSelector(TextSelectionProvider selectionProvider, WidgetTextRenderer textRenderer)
	{
		if (selectionProvider == null)
		{
			throw new ArgumentNullException("selectionProvider");
		}
		SelectionProvider = selectionProvider;
		TextRenderer = textRenderer;
	}

	/// <summary>
	/// Copies settings from the specified WidgetKeyboardTextSelector.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetKeyboardTextSelector other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		Holdable = other.Holdable;
		HoldInitialRepeatInterval = other.HoldInitialRepeatInterval;
		HoldRepeatInterval = other.HoldRepeatInterval;
		PrevKey = other.PrevKey;
		NextKey = other.NextKey;
		UpKey = other.UpKey;
		DownKey = other.DownKey;
		BeginKey = other.BeginKey;
		EndKey = other.EndKey;
		SelectAllKey = other.SelectAllKey;
		AppendSelectionKey = other.AppendSelectionKey;
		DisableDuringImeTextComposition = other.DisableDuringImeTextComposition;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.AfterFrameInput += OnHandleHotkeys;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.AfterFrameInput -= OnHandleHotkeys;
	}

	/// <summary>
	/// Called when hotkeys should be handled.
	/// </summary>
	private void OnHandleHotkeys(object? sender, EventArgs e)
	{
		if (DisableDuringImeTextComposition && App.Keyboard.IsImeComposingText)
		{
			return;
		}
		_suppressInputFiltering = true;
		if (PrevKey != null)
		{
			if (PrevKey.WasPressed)
			{
				_repeater.Reset();
				SelectionProvider.MoveCaretLeft(AppendSelectionKey?.IsDown ?? false);
				_repeater.Tick(App.Clock.Time);
			}
			else if (Holdable && PrevKey.IsDown && _repeater.Tick(App.Clock.Time))
			{
				SelectionProvider.MoveCaretLeft(AppendSelectionKey?.IsDown ?? false);
			}
		}
		if (NextKey != null)
		{
			if (NextKey.WasPressed)
			{
				_repeater.Reset();
				SelectionProvider.MoveCaretRight(AppendSelectionKey?.IsDown ?? false);
				_repeater.Tick(App.Clock.Time);
			}
			else if (Holdable && NextKey.IsDown && _repeater.Tick(App.Clock.Time))
			{
				SelectionProvider.MoveCaretRight(AppendSelectionKey?.IsDown ?? false);
			}
		}
		IInputButton beginKey = BeginKey;
		if (beginKey != null && beginKey.WasPressed)
		{
			MoveCaretToStart();
		}
		beginKey = EndKey;
		if (beginKey != null && beginKey.WasPressed)
		{
			MoveCaretToEnd();
		}
		beginKey = SelectAllKey;
		if (beginKey != null && beginKey.WasPressed)
		{
			SelectionProvider.SelectAll();
		}
		if (TextRenderer != null)
		{
			if (UpKey != null)
			{
				if (UpKey.WasPressed)
				{
					_repeater.Reset();
					MoveCaretUp();
					_repeater.Tick(App.Clock.Time);
				}
				else if (Holdable && UpKey.IsDown && _repeater.Tick(App.Clock.Time))
				{
					MoveCaretUp();
				}
			}
			if (DownKey != null)
			{
				if (DownKey.WasPressed)
				{
					_repeater.Reset();
					MoveCaretDown();
					_repeater.Tick(App.Clock.Time);
				}
				else if (Holdable && DownKey.IsDown && _repeater.Tick(App.Clock.Time))
				{
					MoveCaretDown();
				}
			}
		}
		_suppressInputFiltering = false;
	}

	/// <summary>
	/// Moves the selection caret up one line of text.
	/// </summary>
	private void MoveCaretUp()
	{
		CaretLocation? caretLoc = TextRenderer.GetBestCaretLocationAbove(SelectionProvider.SelectionEnd);
		if (caretLoc.HasValue)
		{
			if (AppendSelectionKey != null && AppendSelectionKey.IsDown)
			{
				SelectionProvider.SelectionEnd = caretLoc.Value;
			}
			else
			{
				SelectionProvider.CaretLocation = caretLoc.Value;
			}
		}
	}

	/// <summary>
	/// Moves the selection caret down one line of text.
	/// </summary>
	private void MoveCaretDown()
	{
		CaretLocation? caretLoc = TextRenderer.GetBestCaretLocationBelow(SelectionProvider.SelectionEnd);
		if (caretLoc.HasValue)
		{
			IInputButton appendSelectionKey = AppendSelectionKey;
			if (appendSelectionKey != null && appendSelectionKey.IsDown)
			{
				SelectionProvider.SelectionEnd = caretLoc.Value;
			}
			else
			{
				SelectionProvider.CaretLocation = caretLoc.Value;
			}
		}
	}

	/// <summary>
	/// Moves the selection caret to the start of the text.
	/// </summary>
	private void MoveCaretToStart()
	{
		CaretLocation caretLoc = new CaretLocation(0, CaretLocation.CharSide.Left);
		IInputButton appendSelectionKey = AppendSelectionKey;
		if (appendSelectionKey != null && appendSelectionKey.IsDown)
		{
			SelectionProvider.SelectionEnd = caretLoc;
		}
		else
		{
			SelectionProvider.CaretLocation = caretLoc;
		}
	}

	/// <summary>
	/// Moves the selection caret to the end of the text.
	/// </summary>
	private void MoveCaretToEnd()
	{
		int index = SelectionProvider.TextProvider.Text.Length - 1;
		CaretLocation caretLoc = new CaretLocation(index, CaretLocation.CharSide.Right);
		IInputButton appendSelectionKey = AppendSelectionKey;
		if (appendSelectionKey != null && appendSelectionKey.IsDown)
		{
			SelectionProvider.SelectionEnd = caretLoc;
		}
		else
		{
			SelectionProvider.CaretLocation = caretLoc;
		}
	}
}
