using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Contains the input buttons associated with the player's keyboard.
/// </summary>
public abstract class Keyboard
{
	/// <summary>
	/// Creates an InputButton out of a hotkey combination.
	/// </summary>
	private class HotkeyInputButton : InputButton
	{
		private readonly Keyboard _kb;

		private readonly Key[] _keys;

		private readonly bool _exclusiveModifiers;

		/// <summary>
		/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
		/// </summary>
		public override bool IsDown => _kb.HotkeyDown(_keys, _exclusiveModifiers);

		/// <summary>
		/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
		/// </summary>
		public override bool WasDown => _kb.HotkeyWasDown(_keys, _exclusiveModifiers);

		/// <summary>
		/// Gets whether this button was pressed between the 2nd-latest and latest calls to InputManager.Poll().
		/// </summary>
		public override bool WasPressed => _kb.HotkeyPressed(_keys, _exclusiveModifiers);

		/// <summary>
		/// Gets whether this button was released between the 2nd-latest and latest calls to InputManager.Poll().
		/// </summary>
		public override bool WasReleased => _kb.HotkeyReleased(_keys, _exclusiveModifiers);

		/// <summary>
		/// Creates a new HotkeyInputButton.
		/// </summary>
		public HotkeyInputButton(Keyboard kb, Key[] keys, bool exclusiveModifiers)
		{
			_kb = kb;
			_keys = (Key[])keys.Clone();
			_exclusiveModifiers = exclusiveModifiers;
		}

		/// <summary>
		/// Returns the InputManager for this InputButton.
		/// </summary>
		protected override InputManager GetInputManager()
		{
			return _kb._im;
		}
	}

	protected readonly InputManager _im;

	[ThreadStatic]
	private static Key[]? s_tempKeys1;

	[ThreadStatic]
	private static Key[]? s_tempKeys2;

	[ThreadStatic]
	private static Key[]? s_tempKeys3;

	[ThreadStatic]
	private static HashSet<Key>? s_tempKeySet;

	public InputButton HwD0 => _im[InputButtonID.HwKeyD0];

	public InputButton HwD1 => _im[InputButtonID.HwKeyD1];

	public InputButton HwD2 => _im[InputButtonID.HwKeyD2];

	public InputButton HwD3 => _im[InputButtonID.HwKeyD3];

	public InputButton HwD4 => _im[InputButtonID.HwKeyD4];

	public InputButton HwD5 => _im[InputButtonID.HwKeyD5];

	public InputButton HwD6 => _im[InputButtonID.HwKeyD6];

	public InputButton HwD7 => _im[InputButtonID.HwKeyD7];

	public InputButton HwD8 => _im[InputButtonID.HwKeyD8];

	public InputButton HwD9 => _im[InputButtonID.HwKeyD9];

	public InputButton HwA => _im[InputButtonID.HwKeyA];

	public InputButton HwB => _im[InputButtonID.HwKeyB];

	public InputButton HwC => _im[InputButtonID.HwKeyC];

	public InputButton HwD => _im[InputButtonID.HwKeyD];

	public InputButton HwE => _im[InputButtonID.HwKeyE];

	public InputButton HwF => _im[InputButtonID.HwKeyF];

	public InputButton HwG => _im[InputButtonID.HwKeyG];

	public InputButton HwH => _im[InputButtonID.HwKeyH];

	public InputButton HwI => _im[InputButtonID.HwKeyI];

	public InputButton HwJ => _im[InputButtonID.HwKeyJ];

	public InputButton HwK => _im[InputButtonID.HwKeyK];

	public InputButton HwL => _im[InputButtonID.HwKeyL];

	public InputButton HwM => _im[InputButtonID.HwKeyM];

	public InputButton HwN => _im[InputButtonID.HwKeyN];

	public InputButton HwO => _im[InputButtonID.HwKeyO];

	public InputButton HwP => _im[InputButtonID.HwKeyP];

	public InputButton HwQ => _im[InputButtonID.HwKeyQ];

	public InputButton HwR => _im[InputButtonID.HwKeyR];

	public InputButton HwS => _im[InputButtonID.HwKeyS];

	public InputButton HwT => _im[InputButtonID.HwKeyT];

	public InputButton HwU => _im[InputButtonID.HwKeyU];

	public InputButton HwV => _im[InputButtonID.HwKeyV];

	public InputButton HwW => _im[InputButtonID.HwKeyW];

	public InputButton HwX => _im[InputButtonID.HwKeyX];

	public InputButton HwY => _im[InputButtonID.HwKeyY];

	public InputButton HwZ => _im[InputButtonID.HwKeyZ];

	public InputButton HwQuote => _im[InputButtonID.HwKeyQuote];

	public InputButton HwBackspace => _im[InputButtonID.HwKeyBackspace];

	public InputButton HwBackslashPipe => _im[InputButtonID.HwKeyBackslashPipe];

	public InputButton HwCapsLock => _im[InputButtonID.HwKeyCapsLock];

	public InputButton HwColon => _im[InputButtonID.HwKeyColon];

	public InputButton HwCommaLesser => _im[InputButtonID.HwKeyCommaLesser];

	public InputButton HwDelete => _im[InputButtonID.HwKeyDelete];

	public InputButton HwDownArrow => _im[InputButtonID.HwKeyDownArrow];

	public InputButton HwEnd => _im[InputButtonID.HwKeyEnd];

	public InputButton HwPlusEquals => _im[InputButtonID.HwKeyPlusEquals];

	public InputButton HwEscape => _im[InputButtonID.HwKeyEscape];

	public InputButton HwF1 => _im[InputButtonID.HwKeyF1];

	public InputButton HwF2 => _im[InputButtonID.HwKeyF2];

	public InputButton HwF3 => _im[InputButtonID.HwKeyF3];

	public InputButton HwF4 => _im[InputButtonID.HwKeyF4];

	public InputButton HwF5 => _im[InputButtonID.HwKeyF5];

	public InputButton HwF6 => _im[InputButtonID.HwKeyF6];

	public InputButton HwF7 => _im[InputButtonID.HwKeyF7];

	public InputButton HwF8 => _im[InputButtonID.HwKeyF8];

	public InputButton HwF9 => _im[InputButtonID.HwKeyF9];

	public InputButton HwF10 => _im[InputButtonID.HwKeyF10];

	public InputButton HwF11 => _im[InputButtonID.HwKeyF11];

	public InputButton HwF12 => _im[InputButtonID.HwKeyF12];

	public InputButton HwF13 => _im[InputButtonID.HwKeyF13];

	public InputButton HwF14 => _im[InputButtonID.HwKeyF14];

	public InputButton HwF15 => _im[InputButtonID.HwKeyF15];

	public InputButton HwTildeBacktick => _im[InputButtonID.HwKeyTildeBacktick];

	public InputButton HwHome => _im[InputButtonID.HwKeyHome];

	public InputButton HwInsert => _im[InputButtonID.HwKeyInsert];

	public InputButton HwLeftBracket => _im[InputButtonID.HwKeyLeftBracket];

	public InputButton HwLeftControl => _im[InputButtonID.HwKeyLeftControl];

	public InputButton HwLeftArrow => _im[InputButtonID.HwKeyLeftArrow];

	public InputButton HwLeftAlt => _im[InputButtonID.HwKeyLeftAlt];

	public InputButton HwLeftShift => _im[InputButtonID.HwKeyLeftShift];

	public InputButton HwMinusUnderscore => _im[InputButtonID.HwKeyMinusUnderscore];

	public InputButton HwNumLock => _im[InputButtonID.HwKeyNumLock];

	public InputButton HwNumPad0 => _im[InputButtonID.HwKeyNumPad0];

	public InputButton HwNumPad1 => _im[InputButtonID.HwKeyNumPad1];

	public InputButton HwNumPad2 => _im[InputButtonID.HwKeyNumPad2];

	public InputButton HwNumPad3 => _im[InputButtonID.HwKeyNumPad3];

	public InputButton HwNumPad4 => _im[InputButtonID.HwKeyNumPad4];

	public InputButton HwNumPad5 => _im[InputButtonID.HwKeyNumPad5];

	public InputButton HwNumPad6 => _im[InputButtonID.HwKeyNumPad6];

	public InputButton HwNumPad7 => _im[InputButtonID.HwKeyNumPad7];

	public InputButton HwNumPad8 => _im[InputButtonID.HwKeyNumPad8];

	public InputButton HwNumPad9 => _im[InputButtonID.HwKeyNumPad9];

	public InputButton HwNumPadEnter => _im[InputButtonID.HwKeyNumPadEnter];

	public InputButton HwNumPadMinus => _im[InputButtonID.HwKeyNumPadMinus];

	public InputButton HwNumPadPeriod => _im[InputButtonID.HwKeyNumPadPeriod];

	public InputButton HwNumPadPlus => _im[InputButtonID.HwKeyNumPadPlus];

	public InputButton HwNumPadSlash => _im[InputButtonID.HwKeyNumPadSlash];

	public InputButton HwNumPadStar => _im[InputButtonID.HwKeyNumPadStar];

	public InputButton HwPageDown => _im[InputButtonID.HwKeyPageDown];

	public InputButton HwPageUp => _im[InputButtonID.HwKeyPageUp];

	public InputButton HwPause => _im[InputButtonID.HwKeyPause];

	public InputButton HwPeriodGreater => _im[InputButtonID.HwKeyPeriodGreater];

	public InputButton HwRightBracket => _im[InputButtonID.HwKeyRightBracket];

	public InputButton HwRightControl => _im[InputButtonID.HwKeyRightControl];

	public InputButton HwEnter => _im[InputButtonID.HwKeyEnter];

	public InputButton HwRightArrow => _im[InputButtonID.HwKeyRightArrow];

	public InputButton HwRightAlt => _im[InputButtonID.HwKeyRightAlt];

	public InputButton HwRightShift => _im[InputButtonID.HwKeyRightShift];

	public InputButton HwScrollLock => _im[InputButtonID.HwKeyScrollLock];

	public InputButton HwSlashQuestion => _im[InputButtonID.HwKeySlashQuestion];

	public InputButton HwSpace => _im[InputButtonID.HwKeySpace];

	public InputButton HwPrintScreen => _im[InputButtonID.HwKeyPrintScreen];

	public InputButton HwTab => _im[InputButtonID.HwKeyTab];

	public InputButton HwUpArrow => _im[InputButtonID.HwKeyUpArrow];

	public InputButton HwLeftCommand => _im[InputButtonID.HwKeyLeftCommand];

	public InputButton HwRightCommand => _im[InputButtonID.HwKeyRightCommand];

	public InputButton HwApps => _im[InputButtonID.HwKeyApps];

	public InputButton ViD0 => _im[InputButtonID.ViKeyD0];

	public InputButton ViD1 => _im[InputButtonID.ViKeyD1];

	public InputButton ViD2 => _im[InputButtonID.ViKeyD2];

	public InputButton ViD3 => _im[InputButtonID.ViKeyD3];

	public InputButton ViD4 => _im[InputButtonID.ViKeyD4];

	public InputButton ViD5 => _im[InputButtonID.ViKeyD5];

	public InputButton ViD6 => _im[InputButtonID.ViKeyD6];

	public InputButton ViD7 => _im[InputButtonID.ViKeyD7];

	public InputButton ViD8 => _im[InputButtonID.ViKeyD8];

	public InputButton ViD9 => _im[InputButtonID.ViKeyD9];

	public InputButton ViA => _im[InputButtonID.ViKeyA];

	public InputButton ViB => _im[InputButtonID.ViKeyB];

	public InputButton ViC => _im[InputButtonID.ViKeyC];

	public InputButton ViD => _im[InputButtonID.ViKeyD];

	public InputButton ViE => _im[InputButtonID.ViKeyE];

	public InputButton ViF => _im[InputButtonID.ViKeyF];

	public InputButton ViG => _im[InputButtonID.ViKeyG];

	public InputButton ViH => _im[InputButtonID.ViKeyH];

	public InputButton ViI => _im[InputButtonID.ViKeyI];

	public InputButton ViJ => _im[InputButtonID.ViKeyJ];

	public InputButton ViK => _im[InputButtonID.ViKeyK];

	public InputButton ViL => _im[InputButtonID.ViKeyL];

	public InputButton ViM => _im[InputButtonID.ViKeyM];

	public InputButton ViN => _im[InputButtonID.ViKeyN];

	public InputButton ViO => _im[InputButtonID.ViKeyO];

	public InputButton ViP => _im[InputButtonID.ViKeyP];

	public InputButton ViQ => _im[InputButtonID.ViKeyQ];

	public InputButton ViR => _im[InputButtonID.ViKeyR];

	public InputButton ViS => _im[InputButtonID.ViKeyS];

	public InputButton ViT => _im[InputButtonID.ViKeyT];

	public InputButton ViU => _im[InputButtonID.ViKeyU];

	public InputButton ViV => _im[InputButtonID.ViKeyV];

	public InputButton ViW => _im[InputButtonID.ViKeyW];

	public InputButton ViX => _im[InputButtonID.ViKeyX];

	public InputButton ViY => _im[InputButtonID.ViKeyY];

	public InputButton ViZ => _im[InputButtonID.ViKeyZ];

	public InputButton ViQuote => _im[InputButtonID.ViKeyQuote];

	public InputButton ViBackspace => _im[InputButtonID.ViKeyBackspace];

	public InputButton ViBackslashPipe => _im[InputButtonID.ViKeyBackslashPipe];

	public InputButton ViCapsLock => _im[InputButtonID.ViKeyCapsLock];

	public InputButton ViColon => _im[InputButtonID.ViKeyColon];

	public InputButton ViCommaLesser => _im[InputButtonID.ViKeyCommaLesser];

	public InputButton ViDelete => _im[InputButtonID.ViKeyDelete];

	public InputButton ViDownArrow => _im[InputButtonID.ViKeyDownArrow];

	public InputButton ViEnd => _im[InputButtonID.ViKeyEnd];

	public InputButton ViPlusEquals => _im[InputButtonID.ViKeyPlusEquals];

	public InputButton ViEscape => _im[InputButtonID.ViKeyEscape];

	public InputButton ViF1 => _im[InputButtonID.ViKeyF1];

	public InputButton ViF2 => _im[InputButtonID.ViKeyF2];

	public InputButton ViF3 => _im[InputButtonID.ViKeyF3];

	public InputButton ViF4 => _im[InputButtonID.ViKeyF4];

	public InputButton ViF5 => _im[InputButtonID.ViKeyF5];

	public InputButton ViF6 => _im[InputButtonID.ViKeyF6];

	public InputButton ViF7 => _im[InputButtonID.ViKeyF7];

	public InputButton ViF8 => _im[InputButtonID.ViKeyF8];

	public InputButton ViF9 => _im[InputButtonID.ViKeyF9];

	public InputButton ViF10 => _im[InputButtonID.ViKeyF10];

	public InputButton ViF11 => _im[InputButtonID.ViKeyF11];

	public InputButton ViF12 => _im[InputButtonID.ViKeyF12];

	public InputButton ViF13 => _im[InputButtonID.ViKeyF13];

	public InputButton ViF14 => _im[InputButtonID.ViKeyF14];

	public InputButton ViF15 => _im[InputButtonID.ViKeyF15];

	public InputButton ViTildeBacktick => _im[InputButtonID.ViKeyTildeBacktick];

	public InputButton ViHome => _im[InputButtonID.ViKeyHome];

	public InputButton ViInsert => _im[InputButtonID.ViKeyInsert];

	public InputButton ViLeftBracket => _im[InputButtonID.ViKeyLeftBracket];

	public InputButton ViControl => _im[InputButtonID.ViKeyControl];

	public InputButton ViLeftArrow => _im[InputButtonID.ViKeyLeftArrow];

	public InputButton ViAlt => _im[InputButtonID.ViKeyAlt];

	public InputButton ViShift => _im[InputButtonID.ViKeyShift];

	public InputButton ViMinusUnderscore => _im[InputButtonID.ViKeyMinusUnderscore];

	public InputButton ViNumLock => _im[InputButtonID.ViKeyNumLock];

	public InputButton ViNumPad0 => _im[InputButtonID.ViKeyNumPad0];

	public InputButton ViNumPad1 => _im[InputButtonID.ViKeyNumPad1];

	public InputButton ViNumPad2 => _im[InputButtonID.ViKeyNumPad2];

	public InputButton ViNumPad3 => _im[InputButtonID.ViKeyNumPad3];

	public InputButton ViNumPad4 => _im[InputButtonID.ViKeyNumPad4];

	public InputButton ViNumPad5 => _im[InputButtonID.ViKeyNumPad5];

	public InputButton ViNumPad6 => _im[InputButtonID.ViKeyNumPad6];

	public InputButton ViNumPad7 => _im[InputButtonID.ViKeyNumPad7];

	public InputButton ViNumPad8 => _im[InputButtonID.ViKeyNumPad8];

	public InputButton ViNumPad9 => _im[InputButtonID.ViKeyNumPad9];

	public InputButton ViNumPadMinus => _im[InputButtonID.ViKeyNumPadMinus];

	public InputButton ViNumPadPeriod => _im[InputButtonID.ViKeyNumPadPeriod];

	public InputButton ViNumPadPlus => _im[InputButtonID.ViKeyNumPadPlus];

	public InputButton ViNumPadSlash => _im[InputButtonID.ViKeyNumPadSlash];

	public InputButton ViNumPadStar => _im[InputButtonID.ViKeyNumPadStar];

	public InputButton ViPageDown => _im[InputButtonID.ViKeyPageDown];

	public InputButton ViPageUp => _im[InputButtonID.ViKeyPageUp];

	public InputButton ViPause => _im[InputButtonID.ViKeyPause];

	public InputButton ViPeriodGreater => _im[InputButtonID.ViKeyPeriodGreater];

	public InputButton ViRightBracket => _im[InputButtonID.ViKeyRightBracket];

	public InputButton ViEnter => _im[InputButtonID.ViKeyEnter];

	public InputButton ViRightArrow => _im[InputButtonID.ViKeyRightArrow];

	public InputButton ViScrollLock => _im[InputButtonID.ViKeyScrollLock];

	public InputButton ViSlashQuestion => _im[InputButtonID.ViKeySlashQuestion];

	public InputButton ViSpace => _im[InputButtonID.ViKeySpace];

	public InputButton ViPrintScreen => _im[InputButtonID.ViKeyPrintScreen];

	public InputButton ViTab => _im[InputButtonID.ViKeyTab];

	public InputButton ViUpArrow => _im[InputButtonID.ViKeyUpArrow];

	public InputButton ViCommand => _im[InputButtonID.ViKeyCommand];

	public InputButton ViApps => _im[InputButtonID.ViKeyApps];

	/// <summary>
	/// Gets the state of the specified key.
	/// </summary>
	public InputButton this[Key key] => _im[key.ToInputButtonID()];

	/// <summary>
	/// Gets the state of the specified hardware key.
	/// </summary>
	public InputButton this[HwKey hwKey] => _im[hwKey.ToInputButtonID()];

	/// <summary>
	/// Gets the state of the specified virtual key.
	/// </summary>
	public InputButton this[ViKey viKey] => _im[viKey.ToInputButtonID()];

	/// <summary>
	/// Gets all of the keys provided by this Keyboard.
	/// </summary>
	public IEnumerable<KeyValuePair<Key, InputButton>> AllKeys
	{
		get
		{
			foreach (Key key in Enum.GetValues(typeof(Key)))
			{
				yield return new KeyValuePair<Key, InputButton>(key, this[key]);
			}
		}
	}

	/// <summary>
	/// Gets all of the hardware keys provided by this Keyboard.
	/// </summary>
	public IEnumerable<KeyValuePair<HwKey, InputButton>> AllHwKeys
	{
		get
		{
			foreach (HwKey hwKey in Enum.GetValues(typeof(HwKey)))
			{
				yield return new KeyValuePair<HwKey, InputButton>(hwKey, this[hwKey]);
			}
		}
	}

	/// <summary>
	/// Gets all of the virtual keys provided by this Keyboard.
	/// </summary>
	public IEnumerable<KeyValuePair<ViKey, InputButton>> AllViKeys
	{
		get
		{
			foreach (ViKey viKey in Enum.GetValues(typeof(ViKey)))
			{
				yield return new KeyValuePair<ViKey, InputButton>(viKey, this[viKey]);
			}
		}
	}

	/// <summary>
	/// Gets the number of typed characters currently in the queue.
	/// </summary>
	public abstract int TypedCharacterCount { get; }

	/// <summary>
	/// Gets a modifiable list of keys that will be considered "modifier keys".
	/// When using any of the Hotkey methods, these keys will, by default,
	/// prevent the hotkey from being pressed if any of these modifier keys are also
	/// pressed and the hotkey combination doesn't include the pressed modifier key.
	/// </summary>
	public List<Key> HotkeyExclusiveModifiers { get; } = new List<Key>
	{
		Key.ViShift,
		Key.ViControl,
		Key.ViAlt,
		Key.ViCommand
	};

	/// <summary>
	/// Gets whether the user is currently composing text using the OS input method editor.
	/// </summary>
	public abstract bool IsImeComposingText { get; }

	/// <summary>
	/// Invoked when the player types a character into the application.
	/// </summary>
	public abstract event EventHandler<TypedChar> CharTyped;

	/// <summary>
	/// Creates the Keyboard for the specified InputManager.
	/// </summary>
	protected Keyboard(InputManager im)
	{
		_im = im;
	}

	/// <summary>
	/// Returns the next character typed by the user and removes it from the queue.
	/// </summary>
	public abstract TypedChar DequeueTypedChar();

	/// <summary>
	/// Returns the next character typed by the user but does not remove it from the queue.
	/// </summary>
	public abstract TypedChar PeekTypedChar();

	/// <summary>
	/// Returns whether the specified key is currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(Key key, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys1 ?? (s_tempKeys1 = new Key[1]);
		keys[0] = key;
		return HotkeyDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key is currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(HwKey key, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key is currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(ViKey key, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(Key key1, Key key2, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys2 ?? (s_tempKeys2 = new Key[2]);
		keys[0] = key1;
		keys[1] = key2;
		return HotkeyDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(HwKey key1, HwKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(ViKey key1, ViKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(Key key1, Key key2, Key key3, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys3 ?? (s_tempKeys3 = new Key[3]);
		keys[0] = key1;
		keys[1] = key2;
		keys[2] = key3;
		return HotkeyDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(HwKey key1, HwKey key2, HwKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(ViKey key1, ViKey key2, ViKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyDown(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys are currently down as of the latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyDown(Key[] hotkeys, bool exclusiveModifiers = true)
	{
		if (hotkeys == null)
		{
			throw new ArgumentNullException("hotkeys");
		}
		if (exclusiveModifiers)
		{
			HashSet<Key> downModifiers = s_tempKeySet ?? (s_tempKeySet = new HashSet<Key>());
			for (int i = 0; i < HotkeyExclusiveModifiers.Count; i++)
			{
				Key modKey = HotkeyExclusiveModifiers[i];
				if (this[modKey].IsDown)
				{
					downModifiers.Add(modKey);
				}
			}
			Key platCmdCtrlKey = GetPlatformCmdCtrlKey().ToKey();
			foreach (Key key in hotkeys)
			{
				if (this[key].IsDown)
				{
					downModifiers.Remove(key);
					if (key == Key.ViPlatformCmdCtrl)
					{
						downModifiers.Remove(platCmdCtrlKey);
					}
					else if (key == platCmdCtrlKey)
					{
						downModifiers.Remove(platCmdCtrlKey);
					}
					continue;
				}
				downModifiers.Clear();
				return false;
			}
			if (downModifiers.Count > 0)
			{
				downModifiers.Clear();
				return false;
			}
			return true;
		}
		foreach (Key key2 in hotkeys)
		{
			if (!this[key2].IsDown)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified key was down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(Key key, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys1 ?? (s_tempKeys1 = new Key[1]);
		keys[0] = key;
		return HotkeyWasDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key was down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(HwKey key, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key was down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(ViKey key, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(Key key1, Key key2, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys2 ?? (s_tempKeys2 = new Key[2]);
		keys[0] = key1;
		keys[1] = key2;
		return HotkeyWasDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(HwKey key1, HwKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(ViKey key1, ViKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(Key key1, Key key2, Key key3, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys3 ?? (s_tempKeys3 = new Key[3]);
		keys[0] = key1;
		keys[1] = key2;
		keys[2] = key3;
		return HotkeyWasDown(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(HwKey key1, HwKey key2, HwKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(ViKey key1, ViKey key2, ViKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyWasDown(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether all of the specified keys were down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyWasDown(Key[] hotkeys, bool exclusiveModifiers = true)
	{
		if (hotkeys == null)
		{
			throw new ArgumentNullException("hotkeys");
		}
		if (exclusiveModifiers)
		{
			HashSet<Key> downModifiers = s_tempKeySet ?? (s_tempKeySet = new HashSet<Key>());
			for (int i = 0; i < HotkeyExclusiveModifiers.Count; i++)
			{
				Key modKey = HotkeyExclusiveModifiers[i];
				if (this[modKey].WasDown)
				{
					downModifiers.Add(modKey);
				}
			}
			Key platCmdCtrlKey = GetPlatformCmdCtrlKey().ToKey();
			foreach (Key key in hotkeys)
			{
				if (this[key].WasDown)
				{
					downModifiers.Remove(key);
					if (key == Key.ViPlatformCmdCtrl)
					{
						downModifiers.Remove(platCmdCtrlKey);
					}
					else if (key == platCmdCtrlKey)
					{
						downModifiers.Remove(platCmdCtrlKey);
					}
					continue;
				}
				downModifiers.Clear();
				return false;
			}
			if (downModifiers.Count > 0)
			{
				downModifiers.Clear();
				return false;
			}
			return true;
		}
		foreach (Key key2 in hotkeys)
		{
			if (!this[key2].WasDown)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified key was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(Key key, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys1 ?? (s_tempKeys1 = new Key[1]);
		keys[0] = key;
		return HotkeyPressed(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(HwKey key, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(ViKey key, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(Key key1, Key key2, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys2 ?? (s_tempKeys2 = new Key[2]);
		keys[0] = key1;
		keys[1] = key2;
		return HotkeyPressed(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(HwKey key1, HwKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(ViKey key1, ViKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(Key key1, Key key2, Key key3, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys3 ?? (s_tempKeys3 = new Key[3]);
		keys[0] = key1;
		keys[1] = key2;
		keys[2] = key3;
		return HotkeyPressed(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(HwKey key1, HwKey key2, HwKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(ViKey key1, ViKey key2, ViKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyPressed(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just pressed.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyPressed(Key[] hotkeys, bool exclusiveModifiers = true)
	{
		if (HotkeyDown(hotkeys, exclusiveModifiers))
		{
			return !HotkeyWasDown(hotkeys, exclusiveModifiers: false);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the key was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(Key key, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys1 ?? (s_tempKeys1 = new Key[1]);
		keys[0] = key;
		return HotkeyReleased(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the key was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(HwKey key, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the key was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(ViKey key, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(Key key1, Key key2, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys2 ?? (s_tempKeys2 = new Key[2]);
		keys[0] = key1;
		keys[1] = key2;
		return HotkeyReleased(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(HwKey key1, HwKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(ViKey key1, ViKey key2, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key1.ToKey(), key2.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(Key key1, Key key2, Key key3, bool exclusiveModifiers = true)
	{
		Key[] keys = s_tempKeys3 ?? (s_tempKeys3 = new Key[3]);
		keys[0] = key1;
		keys[1] = key2;
		keys[2] = key3;
		return HotkeyReleased(keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(HwKey key1, HwKey key2, HwKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(ViKey key1, ViKey key2, ViKey key3, bool exclusiveModifiers = true)
	{
		return HotkeyReleased(key1.ToKey(), key2.ToKey(), key3.ToKey(), exclusiveModifiers);
	}

	/// <summary>
	/// Returns whether the specified key combination was just released.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that were down but not passed to this method will cause this method to return false.</param>
	public bool HotkeyReleased(Key[] hotkeys, bool exclusiveModifiers = true)
	{
		if (!HotkeyDown(hotkeys, exclusiveModifiers))
		{
			return HotkeyWasDown(hotkeys, exclusiveModifiers);
		}
		return false;
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// Any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.
	/// </summary>
	public InputButton CreateHotkey(params Key[] hotkeys)
	{
		return CreateHotkey(hotkeys, true);
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public InputButton CreateHotkey(Key[] hotkeys, bool exclusiveModifiers = true)
	{
		if (hotkeys == null)
		{
			throw new ArgumentNullException("hotkeys");
		}
		return new HotkeyInputButton(this, hotkeys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// Any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.
	/// </summary>
	public InputButton CreateHotkey(params HwKey[] hotkeys)
	{
		return CreateHotkey(hotkeys, true);
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public InputButton CreateHotkey(HwKey[] hotkeys, bool exclusiveModifiers = true)
	{
		if (hotkeys == null)
		{
			throw new ArgumentNullException("hotkeys");
		}
		Key[] keys = new Key[hotkeys.Length];
		for (int i = 0; i < hotkeys.Length; i++)
		{
			keys[i] = hotkeys[i].ToKey();
		}
		return new HotkeyInputButton(this, keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// Any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.
	/// </summary>
	public InputButton CreateHotkey(params ViKey[] hotkeys)
	{
		return CreateHotkey(hotkeys, true);
	}

	/// <summary>
	/// Returns a new InputButton that combines all of the specified keys into a single hotkey combination.
	/// </summary>
	/// <param name="exclusiveModifiers">If true, then any keys listed in HotkeyExclusiveModifiers that are down but not passed to this method will cause this method to return false.</param>
	public InputButton CreateHotkey(ViKey[] hotkeys, bool exclusiveModifiers = true)
	{
		if (hotkeys == null)
		{
			throw new ArgumentNullException("hotkeys");
		}
		Key[] keys = new Key[hotkeys.Length];
		for (int i = 0; i < hotkeys.Length; i++)
		{
			keys[i] = hotkeys[i].ToKey();
		}
		return new HotkeyInputButton(this, keys, exclusiveModifiers);
	}

	/// <summary>
	/// Returns the key that matches the ViPlatformCmdCtrl key.
	/// </summary>
	public abstract ViKey GetPlatformCmdCtrlKey();

	/// <summary>
	/// Returns the name of the specified virtual key as provided by the OS for the current keyboard layout,
	/// or null if no name is available.
	/// </summary>
	public abstract string? GetKeyLabel(ViKey key);

	/// <summary>
	/// Returns the name of the specified hardware key as provided by the OS for the current keyboard layout,
	/// or null if no name is available.
	/// </summary>
	public abstract string? GetKeyLabel(HwKey key);

	/// <summary>
	/// Enables the OS input method editor.
	/// </summary>
	/// <param name="textBoxRect">The screen-relative rectangle of the box into which the user is typing input.</param>
	public abstract void EnableIME(IntRect textBoxRect);

	/// <summary>
	/// Disables the OS input method editor.
	/// </summary>
	public abstract void DisableIME();
}
