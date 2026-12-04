using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Halfling.Geometry;
using Halfling.Windows.Mac;

namespace Halfling.Input.Mac;

internal sealed class SdlInputManager : InputManager
{
	private sealed class SdlMouse : Mouse
	{
		private readonly SdlWindow _window;

		internal SdlMouse(InputManager input, SdlWindow window) : base(input) => _window = window;

		public override void SetLocation(IntVector2 location)
		{
			if (_window.Handle == 0) return;
			IntVector2 logical = _window.ToLogicalCoordinates(location);
			SdlNative.SDL_WarpMouseInWindow(_window.Handle, logical.X, logical.Y);
		}

		// The window intersects the trap with its current drawable bounds after each resize.
		public override void Trap() => Trap(new IntRect(0, 0, int.MaxValue, int.MaxValue));

		public override void Trap(IntRect area) => _window.SetMouseConfinement(area);

		public override void Untrap() => _window.SetMouseConfinement(null);
	}

	private const int ScanCodeCount = 512;
	private const int ButtonCount = (int)InputButtonID.ScrollLockToggle + 1;
	private static readonly InputButtonID[] MouseButtons =
	{
		InputButtonID.MouseLeft, InputButtonID.MouseMiddle, InputButtonID.MouseRight, InputButtonID.Mouse4, InputButtonID.Mouse5
	};
	private readonly SdlWindow _window;
	private readonly bool[] _keysHeld = new bool[ScanCodeCount];
	private readonly bool[] _keysPressed = new bool[ScanCodeCount];
	private readonly InputButtonID?[] _virtualKeys = new InputButtonID?[ScanCodeCount];
	private readonly bool[] _mouseHeld = new bool[MouseButtons.Length];
	private readonly bool[] _mousePressed = new bool[MouseButtons.Length];
	private readonly List<(InputButtonID Id, IInputButton Input)> _buttonOverrides = new();
	private readonly List<(InputAxisID Id, IInputAxis<float> Input)> _axisOverrides = new();
	private readonly List<(InputIntAxisID Id, IInputAxis<int> Input)> _intAxisOverrides = new();
	private bool[] _buttons = new bool[ButtonCount];
	private bool[] _previousButtons = new bool[ButtonCount];
	private float[] _axes = new float[3];
	private float[] _previousAxes = new float[3];
	private int[] _intAxes = new int[2];
	private int[] _previousIntAxes = new int[2];
	private float _wheel;
	private IntVector2 _motion;
	private Vector2? _rawMotion;
	private IntVector2 _cursorLocation;
	private IntVector2? _queuedCursorLocation;
	private IntVector2? _nextCursorLocation;
	private readonly SdlKeyboard _keyboard;
	private bool _keyboardFocused;
	private bool _disposed;

	internal SdlInputManager(SdlWindow window)
	{
		_window = window ?? throw new ArgumentNullException(nameof(window));
		Mouse = new SdlMouse(this, window);
		_keyboard = new SdlKeyboard(this, window);
		_keyboardFocused = window.IsFocused;
		_window.RegisterInputManager(this);
	}

	internal bool AcceptsPlainText => _keyboard.AcceptsPlainText;
	internal void PrepareNativeTextInput() => _keyboard.PrepareNativeTextInput();

	public override Mouse Mouse { get; }
	public override Keyboard Keyboard => _keyboard;
	public override IInputFilter InputFilter { get; set; }

	public override void ClearAllInputs() => ClearPending();

	public override void SetAxisValue(InputAxisID id, float value) => _axes[(int)id] = value;

	public override void SetIntAxisValue(InputIntAxisID id, int value) => _intAxes[(int)id] = value;

	public override void OverrideButton(InputButtonID id, IInputButton overrideWith)
	{
		ArgumentNullException.ThrowIfNull(overrideWith);
		_buttonOverrides.Add((id, overrideWith));
	}

	public override void OverrideAxis(InputAxisID id, IInputAxis<float> overrideWith)
	{
		ArgumentNullException.ThrowIfNull(overrideWith);
		_axisOverrides.Add((id, overrideWith));
	}

	public override void OverrideIntAxis(InputIntAxisID id, IInputAxis<int> overrideWith)
	{
		ArgumentNullException.ThrowIfNull(overrideWith);
		_intAxisOverrides.Add((id, overrideWith));
	}

	protected override void UpdateState()
	{
		if (!_window.IsFocused)
		{
			ClearPending();
		}
		(_buttons, _previousButtons) = (_previousButtons, _buttons);
		Array.Clear(_buttons);
		for (int i = 0; i < _keysHeld.Length; i++)
		{
			if (_keysHeld[i] || _keysPressed[i])
			{
				MarkDown(SdlKeyboard.HardwareButton(i));
				MarkDown(_virtualKeys[i]);
			}
		}
		for (int i = 0; i < MouseButtons.Length; i++)
		{
			_buttons[(int)MouseButtons[i]] = _mouseHeld[i] || _mousePressed[i];
		}
		Array.Clear(_keysPressed);
		Array.Clear(_mousePressed);
		_buttons[(int)InputButtonID.ViKeyPlatformCmdCtrl] = _buttons[(int)InputButtonID.ViKeyCommand];
		int modifiers = SdlNative.SDL_GetModState();
		_buttons[(int)InputButtonID.NumLockToggle] = (modifiers & 0x1000) != 0;
		_buttons[(int)InputButtonID.CapsLockToggle] = (modifiers & 0x2000) != 0;
		_buttons[(int)InputButtonID.ScrollLockToggle] = (modifiers & 0x8000) != 0;

		(_axes, _previousAxes) = (_previousAxes, _axes);
		IntVector2 motion = _window.ToDrawableCoordinates(_motion);
		_axes[(int)InputAxisID.MouseXVelocity] = _rawMotion?.X ?? motion.X;
		_axes[(int)InputAxisID.MouseYVelocity] = _rawMotion?.Y ?? motion.Y;
		_axes[(int)InputAxisID.MouseWheelVelocity] = _wheel;
		_motion = IntVector2.Zero;
		_rawMotion = null;
		_wheel = 0;
		(_intAxes, _previousIntAxes) = (_previousIntAxes, _intAxes);
		if (_window.IsFocused)
		{
			_cursorLocation = _window.ToDrawableCoordinates(_queuedCursorLocation ?? _window.ReadMouseLocation());
			_queuedCursorLocation = _nextCursorLocation;
			_nextCursorLocation = null;
		}
		_intAxes[(int)InputIntAxisID.CursorXLocation] = _cursorLocation.X;
		_intAxes[(int)InputIntAxisID.CursorYLocation] = _cursorLocation.Y;

		foreach (var (id, input) in _buttonOverrides) _buttons[(int)id] = input.IsDown;
		foreach (var (id, input) in _axisOverrides) _axes[(int)id] = input.Value;
		foreach (var (id, input) in _intAxisOverrides) _intAxes[(int)id] = input.Value;
		_keyboard.Advance();
	}

	private void MarkDown(InputButtonID? id)
	{
		if (id.HasValue) _buttons[(int)id.Value] = true;
	}

	internal unsafe void HandleInput(SdlNative.Event ev)
	{
		if (_disposed) return;
		switch (ev.Type)
		{
			case uint type when type == SdlWindow.PlainTextEvent:
				if (_keyboardFocused && AcceptsPlainText) _keyboard.AddChar((char)ev.UserCode);
				break;
			case uint type when type == SdlWindow.RawMouseMotionEvent:
				if (_keyboardFocused) _rawMotion = _rawMotion.GetValueOrDefault() + new Vector2(ev.RawMotionX, ev.RawMotionY);
				break;
			case SdlNative.Window when ev.WindowKind == SdlNative.WindowEvent.FocusLost:
				_keyboardFocused = false;
				ClearPending();
				_keyboard.OnFocusLost();
				break;
			case SdlNative.Window when ev.WindowKind == SdlNative.WindowEvent.FocusGained:
				_keyboardFocused = true;
				_keyboard.OnFocusGained();
				break;
			case SdlNative.KeyDown:
			case SdlNative.KeyUp:
				OnKey(ev);
				break;
			case SdlNative.TextInput:
				_keyboard.CommitText(ReadEventText(ev.Text));
				break;
			case SdlNative.TextEditing:
				_keyboard.EditComposition(ReadEventText(ev.Text), ev.EditingStart);
				break;
			case SdlNative.TextEditingExtended:
				_keyboard.EditComposition(Marshal.PtrToStringUTF8(ev.ExtendedText) ?? string.Empty, ev.ExtendedEditingStart);
				break;
			case SdlNative.MouseMotion:
				_motion += new IntVector2(ev.MotionX, ev.MotionY);
				break;
			case SdlNative.MouseButtonDown:
			case SdlNative.MouseButtonUp:
				int index = ev.MouseButton - 1;
				if ((uint)index < _mouseHeld.Length)
				{
					IntVector2 position = new(ev.MouseButtonX, ev.MouseButtonY);
					QueueCursorLocation(position);
					bool down = ev.Type == SdlNative.MouseButtonDown;
					if (down && !new IntRect(IntVector2.Zero, _window.LogicalSize).Contains(position))
						break;
					_mousePressed[index] |= down && !_mouseHeld[index];
					_mouseHeld[index] = down;
				}
				break;
			case SdlNative.MouseWheel:
				QueueCursorLocation(new IntVector2(ev.WheelMouseX, ev.WheelMouseY));
				float wheel = ev.WheelPreciseY == 0f ? ev.WheelY : ev.WheelPreciseY;
				_wheel += wheel * (ev.WheelDirection == 1u ? -120f : 120f);
				break;
		}
	}

	private void QueueCursorLocation(IntVector2 position)
	{
		if (!_queuedCursorLocation.HasValue) _queuedCursorLocation = position;
		else _nextCursorLocation ??= position;
	}

	private static unsafe string ReadEventText(byte* text)
	{
		ReadOnlySpan<byte> utf8 = new(text, 32);
		int end = utf8.IndexOf((byte)0);
		return Encoding.UTF8.GetString(end >= 0 ? utf8[..end] : utf8);
	}

	private void OnKey(SdlNative.Event ev)
	{
		int scanCode = ev.ScanCode;
		if ((uint)scanCode >= _keysHeld.Length) return;
		bool down = ev.Type == SdlNative.KeyDown;
		if (down)
		{
			_keysPressed[scanCode] = true;
			_virtualKeys[scanCode] = SdlKeyboard.VirtualButton(ev.KeyCode, SdlKeyboard.HardwareButton(scanCode));
			char control = scanCode switch
			{
				40 or 88 => '\n',
				42 => '\b',
				76 => '\u0010',
				_ => '\0'
			};
			if (control != '\0' && !_keyboard.IsImeComposingText) _keyboard.AddChar(control);
		}
		_keysHeld[scanCode] = down;
	}

	private void ClearPending()
	{
		Array.Clear(_keysHeld);
		Array.Clear(_keysPressed);
		Array.Clear(_mouseHeld);
		Array.Clear(_mousePressed);
		_motion = IntVector2.Zero;
		_rawMotion = null;
		_wheel = 0;
		_queuedCursorLocation = null;
		_nextCursorLocation = null;
	}

	protected override InputButton CreateButton(InputButtonID id) => new DelegatedInputButton(this,
		() => ReadButton(id, previous: false), () => ReadButton(id, previous: true));

	private bool ReadButton(InputButtonID id, bool previous)
	{
		bool value = (previous ? _previousButtons : _buttons)[(int)id];
		if (previous) InputFilter?.FilterWasDown(id, this[id], ref value);
		else InputFilter?.FilterIsDown(id, this[id], ref value);
		return value;
	}

	protected override InputAxis CreateFloatAxis(InputAxisID id) => new DelegatedInputAxis(this,
		() => ReadAxis(id, previous: false), () => ReadAxis(id, previous: true));

	private float ReadAxis(InputAxisID id, bool previous)
	{
		float value = (previous ? _previousAxes : _axes)[(int)id];
		if (previous) InputFilter?.FilterPrevValue(id, this[id], ref value);
		else InputFilter?.FilterValue(id, this[id], ref value);
		return value;
	}

	protected override InputIntAxis CreateIntAxis(InputIntAxisID id) => new DelegatedInputIntAxis(this,
		() => ReadIntAxis(id, previous: false), () => ReadIntAxis(id, previous: true));

	private int ReadIntAxis(InputIntAxisID id, bool previous)
	{
		int value = (previous ? _previousIntAxes : _intAxes)[(int)id];
		if (previous) InputFilter?.FilterPrevValue(id, this[id], ref value);
		else InputFilter?.FilterValue(id, this[id], ref value);
		return value;
	}

	public override string GetDebugText()
	{
		StringBuilder text = new("SDL2 input");
		for (int i = 0; i < _buttons.Length; i++)
		{
			if (_buttons[i]) text.Append(' ').Append((InputButtonID)i);
		}
		return text.ToString();
	}

	protected override void Dispose(bool disposing)
	{
		if (_disposed) return;
		_disposed = true;
		_window.UnregisterInputManager(this);
		if (_window.Handle != 0)
			_keyboard.DisableIME();
	}
}
