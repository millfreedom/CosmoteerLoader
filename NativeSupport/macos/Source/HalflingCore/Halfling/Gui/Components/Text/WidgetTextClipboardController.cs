using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that allows the user to copy and paste text to and from the operating system's clipboard.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTextClipboardController : WidgetComponent, TextEditField.IInputFilterSuppressor
{
	private bool _suppressInputFiltering;

	private WidgetTextEditController p_textEditController;

	/// <summary>
	/// Gets or sets the WidgetTextEditController that controls the text typed into the widget.
	/// </summary>
	public WidgetTextEditController TextEditController
	{
		get
		{
			return p_textEditController;
		}
		[MemberNotNull("p_textEditController")]
		set
		{
			p_textEditController = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets whether copying text is allowed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowCopy { get; set; } = true;

	/// <summary>
	/// Gets or sets whether pasting text is allowed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowPaste { get; set; } = true;

	/// <summary>
	/// Gets or sets the IInputButton that can be used to copy the selected text to the clipboard.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? CopyHotkey { get; set; } = App.Keyboard.CreateHotkey(Key.ViPlatformCmdCtrl, Key.ViC);

	/// <summary>
	/// Gets or sets the IInputButton that can be used to paste text from clipboard.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? PasteHotkey { get; set; } = new MultiInputButton(App.Input, ButtonCombineMode.Any, App.Keyboard.CreateHotkey(Key.ViPlatformCmdCtrl, Key.ViV), App.Keyboard.CreateHotkey(Key.ViShift, Key.ViInsert));

	/// <summary>
	/// Gets whether input filtering should currently be suppressed.
	/// </summary>
	bool TextEditField.IInputFilterSuppressor.SuppressInputFiltering => _suppressInputFiltering;

	/// <summary>
	/// Creates a new WidgetTextClipboardController.
	/// </summary>
	/// <param name="textEditController">The WidgetTextEditController that controls the text typed into the widget.</param>
	public WidgetTextClipboardController(WidgetTextEditController textEditController)
	{
		if (textEditController == null)
		{
			throw new ArgumentNullException("textEditController");
		}
		TextEditController = textEditController;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextClipboardController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTextClipboardController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		AllowCopy = other.AllowCopy;
		AllowPaste = other.AllowPaste;
		CopyHotkey = other.CopyHotkey;
		CopyHotkey = other.CopyHotkey;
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
		_suppressInputFiltering = true;
		if (AllowCopy)
		{
			IInputButton copyHotkey = CopyHotkey;
			if (copyHotkey != null && copyHotkey.WasPressed)
			{
				CopyToClipboard();
			}
		}
		if (AllowPaste)
		{
			IInputButton copyHotkey = PasteHotkey;
			if (copyHotkey != null && copyHotkey.WasPressed)
			{
				PasteFromClipboard();
			}
		}
		_suppressInputFiltering = false;
	}

	/// <summary>
	/// Copies the selected text, if any, into the OS's clipboard.
	/// </summary>
	private void CopyToClipboard()
	{
		string selectedText = TextEditController.SelectionProvider.GetSelectedText();
		if (selectedText != null)
		{
			App.Platform.SetClipboardText(selectedText);
		}
	}

	/// <summary>
	/// Pastes any text in the OS's clipboard, if any, into the widget.
	/// </summary>
	private void PasteFromClipboard()
	{
		string clipboardText = App.Platform.GetClipboardText();
		if (clipboardText != null)
		{
			TextEditController.InsertText(clipboardText);
		}
	}
}
