using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that allows the user to position a text caret or select a range of text using the mouse.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetMouseTextSelector : WidgetComponent
{
	private bool _isDragSelecting;

	private bool _isWholeWordSelecting;

	private Time _lastMousePressedTime = Time.MaxValue;

	private CaretLocation _lastMousePressedCaretLocation;

	private TextSelectionProvider p_selectionProvider;

	private WidgetTextRenderer p_textRenderer;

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
	/// Gets or sets the WidgetTextRenderer used to determine what text is being selected.
	/// Assumes that the Text property of the specified WidgetTextRenderer is in sync with
	/// SelectionProvider.TextProvider.
	/// </summary>
	public WidgetTextRenderer TextRenderer
	{
		get
		{
			return p_textRenderer;
		}
		[MemberNotNull("p_textRenderer")]
		set
		{
			p_textRenderer = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the mouse IInputButton that can be used to select text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton MouseButton
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			Widget?.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			field = value;
			Widget?.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Gets or sets the IInputButton that can be held to append text to the selection instead of replacing the selection.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? AppendSelectionKey { get; set; } = App.Keyboard.ViShift;

	/// <summary>
	/// Gets or sets the maximum amount of time between clicks that will result in a whole word being selected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time DoubleClickWordSelectMaxInterval { get; set; } = 0.5f;

	/// <summary>
	/// Gets or sets whether text selection will be disabled while the OS input method editor is composing text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DisableDuringImeTextComposition { get; set; } = true;

	/// <summary>
	/// Gets whether the user is currently drag-selecting text.
	/// </summary>
	public bool IsDragSelecting => _isDragSelecting;

	/// <summary>
	/// Invoked every frame while the user is using the mouse to select text.
	/// </summary>
	public event EventHandler<EventArgs>? SelectingText;

	/// <summary>
	/// Creates a new WidgetMouseTextSelector that allows selection of text using the mouse.
	/// </summary>
	public WidgetMouseTextSelector(TextSelectionProvider selectionProvider, WidgetTextRenderer textRenderer)
	{
		if (selectionProvider == null)
		{
			throw new ArgumentNullException("selectionProvider");
		}
		if (textRenderer == null)
		{
			throw new ArgumentNullException("textRenderer");
		}
		SelectionProvider = selectionProvider;
		TextRenderer = textRenderer;
	}

	/// <summary>
	/// Copies settings from the specified WidgetMouseTextSelector.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetMouseTextSelector other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
		AppendSelectionKey = other.AppendSelectionKey;
		DoubleClickWordSelectMaxInterval = other.DoubleClickWordSelectMaxInterval;
		DisableDuringImeTextComposition = other.DisableDuringImeTextComposition;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.InputDeactivated += OnInputDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.InputDeactivated -= OnInputDeactivated;
		EndSelecting();
	}

	/// <summary>
	/// Called when the attached widget's input is deactivated.
	/// </summary>
	private void OnInputDeactivated(object? sender, EventArgs e)
	{
		EndSelecting();
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		StartSelecting();
	}

	/// <summary>
	/// Should be called to start selecting text.
	/// </summary>
	private void StartSelecting()
	{
		if (!_isDragSelecting && IsActive && Widget.IsInputActive && (!DisableDuringImeTextComposition || !App.Keyboard.IsImeComposingText))
		{
			CaretLocation caretLoc = TextRenderer.GetBestCaretLocation(Root.UIMouseLocation).GetValueOrDefault();
			_isWholeWordSelecting = App.Clock.Time <= _lastMousePressedTime + DoubleClickWordSelectMaxInterval && _lastMousePressedCaretLocation == caretLoc;
			IInputButton appendSelectionKey = AppendSelectionKey;
			CaretLocation startLoc = ((appendSelectionKey != null && appendSelectionKey.IsDown) ? SelectionProvider.SelectionStart : caretLoc);
			CaretLocation endLoc = caretLoc;
			if (_isWholeWordSelecting)
			{
				SelectionProvider.ExpandToWholeWord(ref startLoc, ref endLoc);
			}
			SelectionProvider.SetSelectionRange(startLoc, endLoc);
			Widget.BeforeFrameInput += ContinueSelecting;
			_isDragSelecting = true;
			_lastMousePressedCaretLocation = caretLoc;
			_lastMousePressedTime = App.Clock.Time;
			SelectingText?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Should be called to continue selecting the text.
	/// </summary>
	private void ContinueSelecting(object? sender, EventArgs eventArgs)
	{
		if (!_isDragSelecting || (DisableDuringImeTextComposition && App.Keyboard.IsImeComposingText))
		{
			return;
		}
		if (MouseButton.IsDown)
		{
			CaretLocation startLoc = SelectionProvider.SelectionStart;
			CaretLocation endLoc = TextRenderer.GetBestCaretLocation(Root.UIMouseLocation).GetValueOrDefault();
			if (_isWholeWordSelecting)
			{
				SelectionProvider.ExpandToWholeWord(ref startLoc, ref endLoc);
			}
			SelectionProvider.SetSelectionRange(startLoc, endLoc);
			SelectingText?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			EndSelecting();
		}
	}

	/// <summary>
	/// Should be called to end selecting the text.
	/// </summary>
	private void EndSelecting()
	{
		if (_isDragSelecting)
		{
			Widget.BeforeFrameInput -= ContinueSelecting;
			_isDragSelecting = false;
		}
	}
}
