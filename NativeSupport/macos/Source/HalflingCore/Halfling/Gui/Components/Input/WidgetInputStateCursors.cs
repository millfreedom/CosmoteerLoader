using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Shows a particular mouse Cursor depending on the input state of a widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetInputStateCursors : WidgetComponent
{
	private bool _isBeforeInputRegistered;

	private IInputStateProvider p_inputStateProvider;

	/// <summary>
	/// Gets or sets the IInputStateProvider object that is used to determine which Cursor is shown.
	/// </summary>
	public IInputStateProvider InputStateProvider
	{
		get
		{
			return p_inputStateProvider;
		}
		[MemberNotNull("p_inputStateProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_inputStateProvider)
			{
				if (p_inputStateProvider != null && IsActive)
				{
					WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
				p_inputStateProvider = value;
				if (IsActive)
				{
					WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the Cursor to show when the input state is "Highlighted".
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? HighlightedCursor { get; set; }

	/// <summary>
	/// Gets or sets the Cursor to show when the input state is "Pressed".
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? PressedCursor { get; set; }

	/// <summary>
	/// Creates a new WidgetInputStateCursors.
	/// </summary>
	/// <param name="inputStateProvider">The IInputStateProvider object that is used to determine which Cursor is shown.</param>
	public WidgetInputStateCursors(IInputStateProvider inputStateProvider)
	{
		if (inputStateProvider == null)
		{
			throw new ArgumentNullException("inputStateProvider");
		}
		InputStateProvider = inputStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetInputStateCursors.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetInputStateCursors other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		HighlightedCursor = other.HighlightedCursor;
		PressedCursor = other.PressedCursor;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
		if (HighlightedCursor != null && InputStateProvider.InputState == InputState.Highlighted)
		{
			RegisterBeforeInputCallback();
		}
		else if (PressedCursor != null && InputStateProvider.InputState == InputState.Pressed)
		{
			RegisterBeforeInputCallback();
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
		UnregisterBeforeInputCallback();
	}

	/// <summary>
	/// Called when the input state of the widget has changed.
	/// </summary>
	private void OnInputStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		switch (e.NewValue)
		{
		case InputState.Highlighted:
			if (HighlightedCursor != null)
			{
				RegisterBeforeInputCallback();
			}
			else
			{
				UnregisterBeforeInputCallback();
			}
			break;
		case InputState.Pressed:
			if (PressedCursor != null)
			{
				RegisterBeforeInputCallback();
			}
			else
			{
				UnregisterBeforeInputCallback();
			}
			break;
		default:
			UnregisterBeforeInputCallback();
			break;
		}
	}

	/// <summary>
	/// Registers the OnBeforeFrameInput method to be called if it isn't already registered.
	/// </summary>
	private void RegisterBeforeInputCallback()
	{
		if (!_isBeforeInputRegistered)
		{
			Widget.BeforeFrameInput += OnBeforeFrameInput;
			_isBeforeInputRegistered = true;
		}
	}

	/// <summary>
	/// Unregisters the OnBeforeFrameInput method so that it is no longer called.
	/// </summary>
	private void UnregisterBeforeInputCallback()
	{
		if (_isBeforeInputRegistered)
		{
			Widget.BeforeFrameInput -= OnBeforeFrameInput;
			_isBeforeInputRegistered = false;
		}
	}

	/// <summary>
	/// Called immediately before the entire GUI handles user input.
	/// </summary>
	private void OnBeforeFrameInput(object? sender, EventArgs e)
	{
		switch (InputStateProvider.InputState)
		{
		case InputState.Highlighted:
			if (HighlightedCursor != null)
			{
				Root.Cursor = HighlightedCursor;
			}
			break;
		case InputState.Pressed:
			if (PressedCursor != null)
			{
				Root.Cursor = PressedCursor;
			}
			break;
		}
	}
}
