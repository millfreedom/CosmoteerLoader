using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Windows.Mac;

namespace Halfling.Input.Mac;

internal sealed class SdlKeyboard : Keyboard
{
	private static SdlKeyboard s_textInputOwner;
	private static SdlKeyboard s_preparedKeyboard;
	private static bool s_textInputStarted;

	private readonly SdlWindow _window;
	private Queue<TextInput> _pending = new();
	private Queue<TextInput> _typed = new();
	private (string Text, int CaretIndex) _composition = (string.Empty, 0);
	private IntRect _imeRectangle;
	private bool _imeEnabled;

	internal SdlKeyboard(InputManager input, SdlWindow window) : base(input)
	{
		_window = window;
		SdlNative.SDL_EnableExtendedTextEditing();
		if (!s_textInputStarted) SdlNative.SDL_StopTextInput();
	}
	public override int TypedCharacterCount => _typed.Count;
	public override bool IsImeComposingText => _composition.Text.Length > 0;
	internal bool AcceptsPlainText => !_imeEnabled;
	public override event EventHandler<TypedChar> CharTyped;
	internal (string Text, int CaretIndex)? DequeuedComposition { get; private set; }

	public override TypedChar DequeueTypedChar()
	{
		TextInput input = _typed.Dequeue();
		DequeuedComposition = input.Composition;
		return input.Character;
	}

	public override TypedChar PeekTypedChar() => _typed.Peek().Character;
	public override ViKey GetPlatformCmdCtrlKey() => ViKey.Command;

	public override string GetKeyLabel(HwKey key) => GetKeyLabel(key.ToInputButtonID(), hardware: true);

	public override string GetKeyLabel(ViKey key) =>
		GetKeyLabel((key == ViKey.PlatformCmdCtrl ? GetPlatformCmdCtrlKey() : key).ToInputButtonID(), hardware: false);

	private static string GetKeyLabel(InputButtonID id, bool hardware)
	{
		for (int scanCode = 4; scanCode <= 231; scanCode++)
		{
			InputButtonID? button = HardwareButton(scanCode);
			if (button == null)
				continue;
			int keyCode = SdlNative.SDL_GetKeyFromScancode(scanCode);
			if ((hardware ? button : VirtualButton(keyCode, button)) == id)
				return Marshal.PtrToStringUTF8(SdlNative.SDL_GetKeyName(keyCode));
		}
		return null;
	}

	public override void EnableIME(IntRect textBoxRect)
	{
		_imeRectangle = textBoxRect;
		_imeEnabled = true;
		if (_window.IsFocused) OnFocusGained();
	}

	public override void DisableIME()
	{
		if (!_imeEnabled) return;
		_composition = (string.Empty, 0);
		DequeuedComposition = null;
		_pending.Clear();
		_typed.Clear();
		_imeEnabled = false;
		if (s_textInputOwner == this) s_textInputOwner = null;
		if (s_preparedKeyboard == this) s_preparedKeyboard = null;
		// SDL's queued text belongs to the window, including text for a different keyboard on it.
		if (_window.Handle != 0 && s_textInputOwner?._window != _window && s_preparedKeyboard?._window != _window)
			SdlNative.SDL_FlushTextInput(_window.Id);
	}

	internal void OnFocusGained()
	{
		if (!_imeEnabled || _window.IsClosed) return;
		if (s_textInputOwner != this)
		{
			SdlKeyboard previous = s_textInputOwner;
			s_textInputOwner = this;
			previous?.UpdateComposition(string.Empty, 0);
			if (s_textInputOwner != this) return;
			StartNativeTextInput();
		}
		SetNativeTextInputRect();
	}

	internal void PrepareNativeTextInput()
	{
		// AppKit can deliver the first keystroke before managed polling reaches the focus event.
		if (!_imeEnabled || _window.IsClosed || !_window.IsFocused) return;
		s_preparedKeyboard = this;
		StartNativeTextInput();
		SetNativeTextInputRect();
	}

	private static void StartNativeTextInput()
	{
		SdlNative.SDL_StartTextInput();
		s_textInputStarted = true;
	}

	private void SetNativeTextInputRect()
	{
		IntVector2 origin = _window.ToLogicalCoordinates(_imeRectangle.Location);
		IntVector2 size = _window.ToLogicalCoordinates(_imeRectangle.Size);
		SdlNative.Rect rect = new() { X = origin.X, Y = origin.Y, Width = size.X, Height = size.Y };
		SdlNative.SDL_SetTextInputRect(in rect);
	}

	internal void OnFocusLost()
	{
		if (s_textInputOwner != this) return;
		s_textInputOwner = null;
		UpdateComposition(string.Empty, 0);
	}

	internal static void ReleaseWindow(SdlWindow window)
	{
		if (s_textInputOwner?._window == window) s_textInputOwner.DisableIME();
		if (s_preparedKeyboard?._window == window) s_preparedKeyboard.DisableIME();
	}

	internal static void ApplyPendingTextInputStop()
	{
		if (s_textInputOwner != null || !s_textInputStarted) return;
		if (s_preparedKeyboard?._window.IsFocused == true) return;
		s_preparedKeyboard = null;
		s_textInputStarted = false;
		// SDL stops and flushes text input process-wide. Wait for queued focus and text events first.
		SdlNative.SDL_StopTextInput();
	}

	internal void CommitText(string text)
	{
		if (s_textInputOwner != this) return;
		EditComposition(string.Empty, 0);
		foreach (char character in text)
			AddChar(character == '\r' ? '\n' : character);
	}

	internal void EditComposition(string text, int cursor)
	{
		if (s_textInputOwner != this) return;
		UpdateComposition(text, cursor);
	}

	private void UpdateComposition(string text, int cursor)
	{
		// Cocoa reports the marked-text cursor as a UTF-16 offset, the same units used by the GUI.
		cursor = cursor < 0 ? text.Length : Math.Min(cursor, text.Length);
		var composition = (text, cursor);
		if (_composition == composition) return;
		_composition = composition;
		// A stock no-op keystroke keeps composition ordered alongside committed characters.
		Enqueue(new TypedChar(null, 0), composition);
	}

	internal void AddChar(char character) => Enqueue(new TypedChar(character, 0));

	private void Enqueue(TypedChar typed, (string Text, int CaretIndex)? composition = null)
	{
		_pending.Enqueue(new TextInput(typed, composition));
		CharTyped?.Invoke(this, typed);
	}

	private readonly record struct TextInput(TypedChar Character, (string Text, int CaretIndex)? Composition);

	internal void Advance()
	{
		(_typed, _pending) = (_pending, _typed);
		_pending.Clear();
	}

	// SDL scancodes use the USB keyboard usage page, whereas SDL keycodes carry the active layout.
	internal static InputButtonID? HardwareButton(int scanCode)
	{
		if (scanCode is >= 4 and <= 29) return InputButtonID.HwKeyA + (scanCode - 4);
		if (scanCode is >= 30 and <= 38) return InputButtonID.HwKeyD1 + (scanCode - 30);
		if (scanCode is >= 58 and <= 69) return InputButtonID.HwKeyF1 + (scanCode - 58);
		if (scanCode is >= 89 and <= 97) return InputButtonID.HwKeyNumPad1 + (scanCode - 89);
		if (scanCode is >= 104 and <= 106) return InputButtonID.HwKeyF13 + (scanCode - 104);
		return scanCode switch
		{
			39 => InputButtonID.HwKeyD0,
			40 => InputButtonID.HwKeyEnter,
			41 => InputButtonID.HwKeyEscape,
			42 => InputButtonID.HwKeyBackspace,
			43 => InputButtonID.HwKeyTab,
			44 => InputButtonID.HwKeySpace,
			45 => InputButtonID.HwKeyMinusUnderscore,
			46 => InputButtonID.HwKeyPlusEquals,
			47 => InputButtonID.HwKeyLeftBracket,
			48 => InputButtonID.HwKeyRightBracket,
			49 or 50 or 100 => InputButtonID.HwKeyBackslashPipe,
			51 => InputButtonID.HwKeyColon,
			52 => InputButtonID.HwKeyQuote,
			53 => InputButtonID.HwKeyTildeBacktick,
			54 => InputButtonID.HwKeyCommaLesser,
			55 => InputButtonID.HwKeyPeriodGreater,
			56 => InputButtonID.HwKeySlashQuestion,
			57 => InputButtonID.HwKeyCapsLock,
			70 => InputButtonID.HwKeyPrintScreen,
			71 => InputButtonID.HwKeyScrollLock,
			72 => InputButtonID.HwKeyPause,
			73 => InputButtonID.HwKeyInsert,
			74 => InputButtonID.HwKeyHome,
			75 => InputButtonID.HwKeyPageUp,
			76 => InputButtonID.HwKeyDelete,
			77 => InputButtonID.HwKeyEnd,
			78 => InputButtonID.HwKeyPageDown,
			79 => InputButtonID.HwKeyRightArrow,
			80 => InputButtonID.HwKeyLeftArrow,
			81 => InputButtonID.HwKeyDownArrow,
			82 => InputButtonID.HwKeyUpArrow,
			83 => InputButtonID.HwKeyNumLock,
			84 => InputButtonID.HwKeyNumPadSlash,
			85 => InputButtonID.HwKeyNumPadStar,
			86 => InputButtonID.HwKeyNumPadMinus,
			87 => InputButtonID.HwKeyNumPadPlus,
			88 => InputButtonID.HwKeyNumPadEnter,
			98 => InputButtonID.HwKeyNumPad0,
			99 => InputButtonID.HwKeyNumPadPeriod,
			101 or 118 => InputButtonID.HwKeyApps,
			224 => InputButtonID.HwKeyLeftControl,
			225 => InputButtonID.HwKeyLeftShift,
			226 => InputButtonID.HwKeyLeftAlt,
			227 => InputButtonID.HwKeyLeftCommand,
			228 => InputButtonID.HwKeyRightControl,
			229 => InputButtonID.HwKeyRightShift,
			230 => InputButtonID.HwKeyRightAlt,
			231 => InputButtonID.HwKeyRightCommand,
			_ => null
		};
	}

	private static readonly InputButtonID?[] VirtualFromHardware = CreateVirtualButtons();

	internal static InputButtonID? VirtualButton(int keyCode, InputButtonID? hardware)
	{
		if (keyCode is >= 'a' and <= 'z') return InputButtonID.ViKeyA + (keyCode - 'a');
		if (keyCode is >= '0' and <= '9') return InputButtonID.ViKeyD0 + (keyCode - '0');
		return keyCode switch
		{
			'\'' or '"' => InputButtonID.ViKeyQuote,
			'\\' or '|' => InputButtonID.ViKeyBackslashPipe,
			':' or ';' => InputButtonID.ViKeyColon,
			',' or '<' => InputButtonID.ViKeyCommaLesser,
			'=' or '+' => InputButtonID.ViKeyPlusEquals,
			'`' or '~' => InputButtonID.ViKeyTildeBacktick,
			'[' or '{' => InputButtonID.ViKeyLeftBracket,
			'-' or '_' => InputButtonID.ViKeyMinusUnderscore,
			'.' or '>' => InputButtonID.ViKeyPeriodGreater,
			']' or '}' => InputButtonID.ViKeyRightBracket,
			'/' or '?' => InputButtonID.ViKeySlashQuestion,
			_ => hardware.HasValue ? VirtualFromHardware[(int)hardware.Value] : null
		};
	}

	private static InputButtonID?[] CreateVirtualButtons()
	{
		InputButtonID?[] buttons = new InputButtonID?[(int)InputButtonID.HwKeyApps + 1];
		for (int i = (int)InputButtonID.HwKeyD0; i < buttons.Length; i++)
		{
			InputButtonID key = (InputButtonID)i;
			buttons[i] = key switch
			{
				InputButtonID.HwKeyLeftControl or InputButtonID.HwKeyRightControl => InputButtonID.ViKeyControl,
				InputButtonID.HwKeyLeftShift or InputButtonID.HwKeyRightShift => InputButtonID.ViKeyShift,
				InputButtonID.HwKeyLeftAlt or InputButtonID.HwKeyRightAlt => InputButtonID.ViKeyAlt,
				InputButtonID.HwKeyLeftCommand or InputButtonID.HwKeyRightCommand => InputButtonID.ViKeyCommand,
				InputButtonID.HwKeyNumPadEnter => InputButtonID.ViKeyEnter,
				_ => Enum.Parse<InputButtonID>("Vi" + key.ToString()[2..])
			};
		}
		return buttons;
	}
}
