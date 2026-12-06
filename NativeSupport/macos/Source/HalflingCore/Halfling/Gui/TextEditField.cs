using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Components.Values;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Halfling.Gui;

/// <summary>
/// A widget that supports single- and multi-line text editing with scroll bars.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class TextEditField : ScrollBox, IModifiableTextProvider, ITextProvider, ITextEditProperties
{
	/// <summary>
	/// Specifies which default TextEditField settings should be used.
	/// </summary>
	public enum Style
	{
		/// <summary>
		/// A TextEditField that displays only a single line of text and cannot accept carriage returns.
		/// </summary>
		SingleLine,
		/// <summary>
		/// A TextEditField suitable for allowing the user to enter a secret password, displaying asterisks
		/// instead of typed characters and prevents copying the text in the box to the clipboard.
		/// </summary>
		SingleLinePassword,
		/// <summary>
		/// A TextEditField that can display multiple lines of text and has both horizontal and vertical scroll bars.
		/// </summary>
		MultiLine,
		/// <summary>
		/// A TextEditField that can display multiple lines of text that will wrap to the next line when out of horizontal space.
		/// </summary>
		MultiLineWrapped
	}

	/// <summary>
	/// A simple field into which the user can type and edit a line of text.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class TextFieldWidget : DynamicWidget, IModifiableTextProvider, ITextProvider
	{
		/// <summary>
		/// If creating a TextFieldWidget via the default constructor, then its settings will be copied from here.
		/// </summary>
		public new static TextFieldWidget Default
		{
			get
			{
				if (field == null)
				{
					field = new TextFieldWidget(null);
					field.CopySettingsFrom(DynamicWidget.Default);
					field.AnchorRect = AnchorPresets.Fill;
					field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
					field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
					field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
					field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
					field.StateNormalNineSlice.CenterSprite.VertexColor = Color.White;
					field.StateHighlightedNineSlice.CopySettingsFrom(field.StateNormalNineSlice);
					field.StatePressedNineSlice.CopySettingsFrom(field.StateNormalNineSlice);
					field.StateDisabledNineSlice.CenterSprite.VertexColor = new Color(0.8f, 0.8f, 0.8f, 0.8f);
					field.StateEnabledTextRenderer.Color = Color.Black;
					field.StateEnabledTextRenderer.HAlignment = HAlignment.Left;
					field.StateEnabledTextRenderer.VAlignment = VAlignment.Top;
					field.StateEnabledTextRenderer.OversizeMode = OversizeMode.None;
					field.StateEnabledTextRenderer.XmlFormatting = false;
					field.StateEnabledTextRenderer.Padding = new Borders(3f);
					field.StateEnabledTextRenderer.Clip = true;
					field.StateDisabledTextRenderer.Color = Color.Gray;
					field.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
					field.StateDisabledTextRenderer.VAlignment = VAlignment.Top;
					field.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
					field.StateDisabledTextRenderer.XmlFormatting = false;
					field.StateDisabledTextRenderer.Padding = new Borders(3f);
					field.StateDisabledTextRenderer.Clip = true;
					Cursor caretCursor = App.Window.Cursors.GetOSCursor(OSCursor.IBeam);
					field.Cursors.HighlightedCursor = caretCursor;
					field.Cursors.PressedCursor = caretCursor;
					field.TextSelectionRenderer.HighlightColor = Color.Gray;
					field.TextSelectionRenderer.Clip = true;
					field.TextCaretRenderer.CaretColor = Color.Black;
					field.TextCaretRenderer.CaretWidth = 2f;
					field.TextCaretRenderer.Clip = true;
					field.TextEditController.CharFilter = CharFilters.NonNewline;
					field.FocusController.EnableClickInsideToFocus = true;
					field.FocusController.EnableClickOutsideToDefocus = true;
					field.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
					field.AutoSize.AutoHeightMode = AutoSizeMode.CalculateOnly;
				}
				return field;
			}
			set;
		}

		/// <summary>
		/// Gets the settings for the text shown when this button is not in its "Disabled" state.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextRenderer StateEnabledTextRenderer { get; }

		/// <summary>
		/// Gets the settings for the text shown when this button is in its "Disabled" state.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextRenderer StateDisabledTextRenderer { get; }

		/// <summary>
		/// Gets the settings for the mouse-over and mouse-pressed cursors.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetInputStateCursors Cursors { get; }

		/// <summary>
		/// Gets the settings for how and when the user can click to focus this widget.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetMouseFocusController FocusController { get; }

		/// <summary>
		/// Gets the audio sound effects to play when the focus state of this widget changes.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetFocusStateAudio FocusStateAudio { get; }

		/// <summary>
		/// Gets the current state of the text selection.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public TextSelectionProvider TextSelection { get; }

		/// <summary>
		/// Gets the settings for how text can be selected using the mouse.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetMouseTextSelector MouseTextSelector { get; }

		/// <summary>
		/// Gets the settings for how text can be selected using the keyboard.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetKeyboardTextSelector KeyboardTextSelector { get; }

		/// <summary>
		/// Gets the settings for the text selection highlight.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextSelectionRenderer TextSelectionRenderer { get; }

		/// <summary>
		/// Gets the settings for the text caret.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextCaretRenderer TextCaretRenderer { get; }

		/// <summary>
		/// Gets the settings for how text can be edited.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextEditController TextEditController { get; }

		/// <summary>
		/// Gets the settings for copying and pasting to and from the operating system's clipboard.
		/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true, ReadContentOnly = true)]
		public WidgetTextClipboardController ClipboardController { get; }

		/// <summary>
		/// Gets or sets the text displayed on this TextFieldWidget.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true)]
		public string Text
		{
			get;
			set
			{
				if (value == null)
				{
					throw new ArgumentNullException("value");
				}
				value = value.RemoveCharacters((char c) => (!char.IsWhiteSpace(c) && char.IsControl(c)) || char.IsSurrogate(c));
				if (value.Length > MaxTextLength)
				{
					value = value.Remove(MaxTextLength);
				}
				if (value != field)
				{
					string oldValue = field;
					StateEnabledTextRenderer.Text = value;
					StateDisabledTextRenderer.Text = value;
					field = value;
					TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldValue, Text));
				}
			}
		} = "";

		/// <summary>
		/// Gets or sets the maximum length of the text.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		[Serialize(Optional = true)]
		public int MaxTextLength
		{
			get;
			set
			{
				if (value < 0)
				{
					throw new ArgumentOutOfRangeException("value");
				}
				field = value;
				if (Text.Length > value)
				{
					Text = Text.Remove(value);
				}
			}
		} = int.MaxValue;

		/// <summary>
		/// Invoked when the Text property has been changed.
		/// </summary>
		public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

		/// <summary>
		/// Creates a new TextFieldWidget.
		/// </summary>
		/// <param name="copySettingsFrom">If not null, copies settings from the specified TextFieldWidget.</param>
		public TextFieldWidget(TextFieldWidget? copySettingsFrom)
			: base(null)
		{
			Cursors = new WidgetInputStateCursors(InputStateController);
			Components.Add(Cursors);
			StateEnabledTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
			Components.Add(StateEnabledTextRenderer);
			StateDisabledTextRenderer = new WidgetTextRenderer(StateDisabledNineSlice);
			Components.Add(StateDisabledTextRenderer);
			FocusController = new WidgetMouseFocusController(new FocusedWidgetManager());
			Components.Add(FocusController);
			FocusStateAudio = new WidgetFocusStateAudio(FocusController);
			Components.Add(FocusStateAudio);
			TextSelection = new TextSelectionProvider(this);
			MouseTextSelector = new WidgetMouseTextSelector(TextSelection, StateEnabledTextRenderer);
			Components.Add(MouseTextSelector);
			KeyboardTextSelector = new WidgetKeyboardTextSelector(TextSelection, StateEnabledTextRenderer);
			Components.Add(KeyboardTextSelector);
			TextSelectionRenderer = new WidgetTextSelectionRenderer(StateEnabledTextRenderer, TextSelection);
			Components.Insert(Components.IndexOf(StateEnabledTextRenderer), TextSelectionRenderer);
			TextCaretRenderer = new WidgetTextCaretRenderer(StateEnabledTextRenderer, TextSelection);
			Components.Add(TextCaretRenderer);
			TextEditController = new WidgetTextEditController(TextSelection);
			Components.Add(TextEditController);
			ClipboardController = new WidgetTextClipboardController(TextEditController);
			Components.Add(ClipboardController);
			ComponentToggles[MouseTextSelector] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[KeyboardTextSelector] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[TextEditController] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[ClipboardController] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[TextCaretRenderer] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[TextSelectionRenderer] = new FocusStateToggle(FocusController, onWhenFocused: true);
			ComponentToggles[StateEnabledTextRenderer] = new InputStateToggle(InputStateController, ~(InputState.Disabled | InputState.InactiveDisabled));
			ComponentToggles[StateDisabledTextRenderer] = new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled);
			AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateEnabledTextRenderer, StateDisabledTextRenderer));
			if (copySettingsFrom != null)
			{
				CopySettingsFrom(copySettingsFrom);
			}
		}

		/// <summary>
		/// Creates a new TextFieldWidget, copying settings from TextFieldWidget.Default.
		/// </summary>
		public TextFieldWidget()
			: this(Default)
		{
		}

		/// <summary>
		/// Copies settings from the specified TextFieldWidget.
		/// All properties that will be copied are documented as such; any other properties will not be copied.
		/// </summary>
		public void CopySettingsFrom(TextFieldWidget other)
		{
			if (other == null)
			{
				throw new ArgumentNullException("other");
			}
			DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
			{
				StateEnabledTextRenderer.CopySettingsFrom(other.StateEnabledTextRenderer);
				StateDisabledTextRenderer.CopySettingsFrom(other.StateDisabledTextRenderer);
				Cursors.CopySettingsFrom(other.Cursors);
				FocusController.CopySettingsFrom(other.FocusController);
				FocusStateAudio.CopySettingsFrom(other.FocusStateAudio);
				MouseTextSelector.CopySettingsFrom(other.MouseTextSelector);
				KeyboardTextSelector.CopySettingsFrom(other.KeyboardTextSelector);
				TextSelectionRenderer.CopySettingsFrom(other.TextSelectionRenderer);
				TextCaretRenderer.CopySettingsFrom(other.TextCaretRenderer);
				TextEditController.CopySettingsFrom(other.TextEditController);
				ClipboardController.CopySettingsFrom(other.ClipboardController);
				Text = other.Text;
				MaxTextLength = other.MaxTextLength;
			});
		}
	}

	/// <summary>
	/// Blocks input to the rest of the application while the TextEditField is focused.
	/// </summary>
	private class InputFilter : BaseInputFilter
	{
		private readonly WidgetKeyboardTextSelector _keyboardTextSelector;

		private readonly WidgetTextClipboardController _clipboardController;

		/// <summary>
		/// Creates a new InputFilter.
		/// </summary>
		public InputFilter(WidgetKeyboardTextSelector keyboardTextSelector, WidgetTextClipboardController clipboardController)
		{
			_keyboardTextSelector = keyboardTextSelector;
			_clipboardController = clipboardController;
		}

		/// <summary>
		/// Called whenever the "IsDown" or "WasDown" state of an input button is checked.
		/// </summary>
		/// <remarks>
		/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
		/// </remarks>
		/// <param name="id">The ID of the button being checked.</param>
		/// <param name="btn">The InputButton object representing the button being checked.</param>
		/// <param name="down">Modify this to change the "IsDown" or "WasDown" state of the input button.</param>
		protected override void FilterIsDownOrWasDown(InputButtonID id, InputButton btn, ref bool down)
		{
			if (((IInputFilterSuppressor)_keyboardTextSelector).SuppressInputFiltering || ((IInputFilterSuppressor)_clipboardController).SuppressInputFiltering)
			{
				return;
			}
			switch (id)
			{
			case InputButtonID.MouseLeft:
			case InputButtonID.MouseRight:
			case InputButtonID.MouseMiddle:
			case InputButtonID.Mouse4:
			case InputButtonID.Mouse5:
			case InputButtonID.HwKeyDownArrow:
			case InputButtonID.HwKeyEnd:
			case InputButtonID.HwKeyEscape:
			case InputButtonID.HwKeyF1:
			case InputButtonID.HwKeyF2:
			case InputButtonID.HwKeyF3:
			case InputButtonID.HwKeyF4:
			case InputButtonID.HwKeyF5:
			case InputButtonID.HwKeyF6:
			case InputButtonID.HwKeyF7:
			case InputButtonID.HwKeyF8:
			case InputButtonID.HwKeyF9:
			case InputButtonID.HwKeyF10:
			case InputButtonID.HwKeyF11:
			case InputButtonID.HwKeyF12:
			case InputButtonID.HwKeyF13:
			case InputButtonID.HwKeyF14:
			case InputButtonID.HwKeyF15:
			case InputButtonID.HwKeyHome:
			case InputButtonID.HwKeyInsert:
			case InputButtonID.HwKeyLeftControl:
			case InputButtonID.HwKeyLeftArrow:
			case InputButtonID.HwKeyLeftAlt:
			case InputButtonID.HwKeyNumLock:
			case InputButtonID.HwKeyPageDown:
			case InputButtonID.HwKeyPageUp:
			case InputButtonID.HwKeyPause:
			case InputButtonID.HwKeyRightControl:
			case InputButtonID.HwKeyRightArrow:
			case InputButtonID.HwKeyRightAlt:
			case InputButtonID.HwKeyScrollLock:
			case InputButtonID.HwKeyPrintScreen:
			case InputButtonID.HwKeyUpArrow:
			case InputButtonID.HwKeyLeftCommand:
			case InputButtonID.HwKeyRightCommand:
			case InputButtonID.HwKeyApps:
			case InputButtonID.ViKeyDownArrow:
			case InputButtonID.ViKeyEnd:
			case InputButtonID.ViKeyEscape:
			case InputButtonID.ViKeyF1:
			case InputButtonID.ViKeyF2:
			case InputButtonID.ViKeyF3:
			case InputButtonID.ViKeyF4:
			case InputButtonID.ViKeyF5:
			case InputButtonID.ViKeyF6:
			case InputButtonID.ViKeyF7:
			case InputButtonID.ViKeyF8:
			case InputButtonID.ViKeyF9:
			case InputButtonID.ViKeyF10:
			case InputButtonID.ViKeyF11:
			case InputButtonID.ViKeyF12:
			case InputButtonID.ViKeyF13:
			case InputButtonID.ViKeyF14:
			case InputButtonID.ViKeyF15:
			case InputButtonID.ViKeyHome:
			case InputButtonID.ViKeyInsert:
			case InputButtonID.ViKeyControl:
			case InputButtonID.ViKeyLeftArrow:
			case InputButtonID.ViKeyAlt:
			case InputButtonID.ViKeyNumLock:
			case InputButtonID.ViKeyPageDown:
			case InputButtonID.ViKeyPageUp:
			case InputButtonID.ViKeyPause:
			case InputButtonID.ViKeyRightArrow:
			case InputButtonID.ViKeyScrollLock:
			case InputButtonID.ViKeyPrintScreen:
			case InputButtonID.ViKeyUpArrow:
			case InputButtonID.ViKeyCommand:
			case InputButtonID.ViKeyApps:
			case InputButtonID.ViKeyPlatformCmdCtrl:
			case InputButtonID.CapsLockToggle:
			case InputButtonID.NumLockToggle:
			case InputButtonID.ScrollLockToggle:
				if (btn == _keyboardTextSelector.AppendSelectionKey || btn == _keyboardTextSelector.BeginKey || btn == _keyboardTextSelector.DownKey || btn == _keyboardTextSelector.EndKey || btn == _keyboardTextSelector.NextKey || btn == _keyboardTextSelector.PrevKey || btn == _keyboardTextSelector.SelectAllKey || btn == _keyboardTextSelector.UpKey || btn == _clipboardController.CopyHotkey || btn == _clipboardController.PasteHotkey)
				{
					down = false;
				}
				break;
			default:
				down = false;
				break;
			}
		}
	}

	/// <summary>
	/// Allows the implementing component to suppress TextEditField's input filtering.
	/// </summary>
	internal interface IInputFilterSuppressor
	{
		/// <summary>
		/// Gets whether input filtering should currently be suppressed.
		/// </summary>
		bool SuppressInputFiltering { get; }
	}

	private readonly Repeater _scrollRepeater = new Repeater(Time.Zero, Time.Zero);

	private readonly InputFilter _inputFilter;

	/// <summary>
	/// If creating a new TextEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static TextEditField DefaultSingleLine
	{
		get
		{
			if (field == null)
			{
				field = new TextEditField(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.Height = 28f;
				field.InternalTextField.CopySettingsFrom(TextFieldWidget.Default);
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new TextEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static TextEditField DefaultSingleLinePassword
	{
		get
		{
			if (field == null)
			{
				field = new TextEditField(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.Height = 28f;
				field.InternalTextField.CopySettingsFrom(TextFieldWidget.Default);
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
				field.CharacterMask = (char c) => '●';
				field.ClipboardController.AllowCopy = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new TextEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static TextEditField DefaultMultiLine
	{
		get
		{
			if (field == null)
			{
				field = new TextEditField(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.InternalTextField.CopySettingsFrom(TextFieldWidget.Default);
				field.TextEditController.CharFilter = null;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Always;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new TextEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static TextEditField DefaultMultiLineWrapped
	{
		get
		{
			if (field == null)
			{
				field = new TextEditField(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.InternalTextField.CopySettingsFrom(TextFieldWidget.Default);
				field.StateEnabledTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.TextEditController.CharFilter = null;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
				field.HorizontalScrollBar.SelfActive = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the underlying TextEditField that contains the actual editable text.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public TextFieldWidget InternalTextField { get; }

	/// <summary>
	/// Gets the settings for the text shown when this button is not in its "Disabled" state.
	/// This is a shortcut property for InternalTextField.StateEnabledTextRenderer.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextRenderer StateEnabledTextRenderer => InternalTextField.StateEnabledTextRenderer;

	/// <summary>
	/// Gets the settings for the text shown when this button is in its "Disabled" state.
	/// This is a shortcut property for InternalTextField.StateDisabledTextRenderer.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextRenderer StateDisabledTextRenderer => InternalTextField.StateDisabledTextRenderer;

	/// <summary>
	/// Gets the settings for the mouse-over and mouse-pressed cursors.
	/// This is a shortcut property for InternalTextField.Cursors.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetInputStateCursors Cursors => InternalTextField.Cursors;

	/// <summary>
	/// Gets the settings for how and when the user can click to focus this widget.
	/// This is a shortcut property for InternalTextField.FocusController.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetMouseFocusController FocusController => InternalTextField.FocusController;

	/// <summary>
	/// Gets the current state of the text selection.
	/// This is a shortcut property for InternalTextField.TextSelection.
	/// </summary>
	public TextSelectionProvider TextSelection => InternalTextField.TextSelection;

	/// <summary>
	/// Gets the settings for how text can be selected using the mouse.
	/// This is a shortcut property for InternalTextField.MouseTextSelector.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetMouseTextSelector MouseTextSelector => InternalTextField.MouseTextSelector;

	/// <summary>
	/// Gets the settings for how text can be selected using the keyboard.
	/// This is a shortcut property for InternalTextField.KeyboardTextSelector.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetKeyboardTextSelector KeyboardTextSelector => InternalTextField.KeyboardTextSelector;

	/// <summary>
	/// Gets the settings for the text selection highlight.
	/// This is a shortcut property for InternalTextField.TextSelectionRenderer.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextSelectionRenderer TextSelectionRenderer => InternalTextField.TextSelectionRenderer;

	/// <summary>
	/// Gets the settings for the text caret.
	/// This is a shortcut property for InternalTextField.TextCaretRenderer.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextCaretRenderer TextCaretRenderer => InternalTextField.TextCaretRenderer;

	/// <summary>
	/// Gets the settings for how text can be edited.
	/// This is a shortcut property for InternalTextField.TextEditController.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextEditController TextEditController => InternalTextField.TextEditController;

	/// <summary>
	/// Gets the settings for copying and pasting to and from the operating system's clipboard.
	/// This is a shortcut property for InternalTextField.ClipboardController.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetTextClipboardController ClipboardController => InternalTextField.ClipboardController;

	/// <summary>
	/// Gets or sets the text displayed on this TextEditField.
	/// This is a shortcut property for InternalTextField.Text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public string Text
	{
		get
		{
			return InternalTextField.Text;
		}
		set
		{
			InternalTextField.Text = value;
		}
	}

	/// <summary>
	/// Gets or sets the maximum length of the text.
	/// This is a shortcut property for InternalTextField.MaxTextLength.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public int MaxTextLength
	{
		get
		{
			return InternalTextField.MaxTextLength;
		}
		set
		{
			InternalTextField.MaxTextLength = value;
		}
	}

	/// <summary>
	/// Sets the optional CharacterMask used to change one character into another during rendering.
	/// This can be useful for implementing password fields. If null, then the character will be rendered as-is.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public CharacterMask CharacterMask
	{
		set
		{
			StateEnabledTextRenderer.CharacterMask = value;
			StateDisabledTextRenderer.CharacterMask = value;
		}
	}

	/// <summary>
	/// Gets or sets the CharFilter used to filter out or modify unwanted typed characters.
	/// This is a shortcut property for InternalTextField.TextEditController.CharFilter.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	CharFilter? ITextEditProperties.CharFilter
	{
		get
		{
			return InternalTextField.TextEditController.CharFilter;
		}
		set
		{
			InternalTextField.TextEditController.CharFilter = value;
		}
	}

	/// <summary>
	/// Gets or sets whether input to the rest of the application should be blocked while this TextEditField is focused and receiving input from the user.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public bool BlockOtherInputWhileFocused { get; set; }

	/// <summary>
	/// Gets or sets whether the OS Input Method Editor should be automatically enabled while this TextEditField is in focus.
	/// </summary>
	public bool AutoEnableIME { get; set; } = true;

	/// <summary>
	/// Invoked when the Text property has been changed.
	/// This is a shortcut property for InternalTextField.TextChanged.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>> TextChanged
	{
		add
		{
			InternalTextField.TextChanged += value;
		}
		remove
		{
			InternalTextField.TextChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new TextEditField.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified TextEditField.</param>
	public TextEditField(TextEditField? copySettingsFrom)
		: base(null)
	{
		InternalTextField = new TextFieldWidget(null);
		InternalTextField.TextSelection.SelectionChanged += OnTextSelectionChanged;
		InternalTextField.MouseTextSelector.SelectingText += OnMouseSelectingText;
		Children.Add(InternalTextField);
		_inputFilter = new InputFilter(InternalTextField.KeyboardTextSelector, InternalTextField.ClipboardController);
		ScrollBarController.ContentsBoundsProvider = InternalTextField.StateEnabledTextRenderer;
		Children.OffsetProvider = null;
		IValueProvider<Vector2> offsetProvider = new TwoFloatProvider(new NegativeFloatProvider(HorizontalScrollBar), new NegativeFloatProvider(VerticalScrollBar));
		InternalTextField.StateEnabledTextRenderer.OffsetProvider = offsetProvider;
		InternalTextField.StateDisabledTextRenderer.OffsetProvider = offsetProvider;
		InternalTextField.FocusController.Focused += OnFocused;
		InternalTextField.FocusController.Defocused += OnDefocused;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new TextEditField, copying settings from the default TextExitBox for the specified style.
	/// </summary>
	public TextEditField(Style style)
		: this(GetDefaultFor(style))
	{
	}

	/// <summary>
	/// Copies settings from the specified TextEditField.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(TextEditField other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			InternalTextField.CopySettingsFrom(other.InternalTextField);
			BlockOtherInputWhileFocused = other.BlockOtherInputWhileFocused;
			AutoEnableIME = other.AutoEnableIME;
		});
	}

	/// <summary>
	/// When not overridden in a derived class, causes the view to scroll to the caret location.
	/// </summary>
	protected virtual void OnTextSelectionChanged(object? sender, TextSelectionEventArgs textSelectionEventArgs)
	{
		_scrollRepeater.InitialInterval = InternalTextField.KeyboardTextSelector.HoldInitialRepeatInterval;
		_scrollRepeater.RepeatInterval = InternalTextField.KeyboardTextSelector.HoldRepeatInterval;
		if (!InternalTextField.MouseTextSelector.IsDragSelecting)
		{
			AfterFrameInput += _AfterInput;
		}
		void _AfterInput(object? obj, EventArgs e2)
		{
			ScrollToCaretLoc(limitDistance: false);
			AfterFrameInput -= _AfterInput;
		}
	}

	/// <summary>
	/// When not overridden in a derived class, causes the view to scroll to the caret location at a regular interval.
	/// </summary>
	protected virtual void OnMouseSelectingText(object? sender, EventArgs e)
	{
		_scrollRepeater.InitialInterval = InternalTextField.KeyboardTextSelector.HoldInitialRepeatInterval;
		_scrollRepeater.RepeatInterval = InternalTextField.KeyboardTextSelector.HoldRepeatInterval;
		if (_scrollRepeater.Tick(App.Clock.Time))
		{
			ScrollToCaretLoc(limitDistance: true);
		}
	}

	/// <summary>
	/// Scrolls the view to the caret location.
	/// </summary>
	/// <param name="limitDistance">If true, the distance scrolled will be limited to the size of the caret.</param>
	protected void ScrollToCaretLoc(bool limitDistance)
	{
		if (IsInputActive && IsActive)
		{
			Rect caretLoc = InternalTextField.StateEnabledTextRenderer.GetCaretRect(InternalTextField.TextSelection.SelectionEnd);
			float maxDelta = (limitDistance ? caretLoc.Height : float.MaxValue);
			caretLoc = InternalTextField.StateEnabledTextRenderer.Padding.ExtendRect(caretLoc);
			bool isMultiline = TextEditController.CharFilter == null || TextEditController.CharFilter('\n') == '\n';
			ScrollBarController.ScrollTo(caretLoc, maxDelta, isMultiline ? maxDelta : 0f);
		}
	}

	/// <summary>
	/// Returns the default TextEditField for the specified style.
	/// </summary>
	private static TextEditField GetDefaultFor(Style style)
	{
		return style switch
		{
			Style.SingleLine => DefaultSingleLine, 
			Style.SingleLinePassword => DefaultSingleLinePassword, 
			Style.MultiLine => DefaultMultiLine, 
			Style.MultiLineWrapped => DefaultMultiLineWrapped, 
			_ => throw new NotSupportedException($"Unknown style '{style}'."), 
		};
	}

	/// <summary>
	/// Called when this TextEditField is focused.
	/// </summary>
	private void OnFocused(object? sender, EventArgs e)
	{
		if (BlockOtherInputWhileFocused)
		{
			Root.AddOneTimePreInputCallback(delegate
			{
				Root.InputFilter = _inputFilter;
			});
		}
		if (AutoEnableIME)
		{
			App.Keyboard.EnableIME((IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(ScreenRect)));
			ScreenRectChanged += OnScreenRectChangedIme;
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Called when this TextEditField is defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		if (BlockOtherInputWhileFocused)
		{
			Root.InputFilter = null;
		}
		if (AutoEnableIME)
		{
			ScreenRectChanged -= OnScreenRectChangedIme;
			App.Keyboard.DisableIME();
		}
	}

	/// <summary>
	/// Called when this widget's screen rect has changed while the IME is active.
	/// </summary>
	private void OnScreenRectChangedIme(object? sender, RectEventArgs e)
	{
		App.Keyboard.EnableIME((IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(ScreenRect)));
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}
