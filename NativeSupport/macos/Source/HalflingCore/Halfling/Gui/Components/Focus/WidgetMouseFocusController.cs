using System;
using Halfling.Gui.Components.Input;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Focus;

/// <summary>
/// Extends the WidgetFocusController class such that the mouse can be used in various ways to focus and defocus the Widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetMouseFocusController : WidgetFocusController
{
	/// <summary>
	/// Gets or sets whether clicking the inside of the Widget will cause it to be focused.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableClickInsideToFocus { get; set; } = true;

	/// <summary>
	/// Gets or sets whether clicking inside of the Widget will cause its focus to be relinquished.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableClickInsideToDefocus { get; set; }

	/// <summary>
	/// Gets or sets whether clicking outside of the Widget will cause its focus to be relinquished.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableClickOutsideToDefocus
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (IsFocused)
			{
				if (field)
				{
					Widget.AfterFrameInput += OnCheckClickOutsideToDefocus;
				}
				else
				{
					Widget.AfterFrameInput -= OnCheckClickOutsideToDefocus;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether moving the mouse inside the Widget will cause it to be focused.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableMouseEnterToFocus { get; set; }

	/// <summary>
	/// Gets or sets whether moving the mouse outside of the Widget will cause its focus to be relinquished.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableMouseLeaveToDefocus { get; set; }

	/// <summary>
	/// When EnableClickOutsideToDefocus is true or EnableMouseLeaveToDefocus is true, gets or sets
	/// whether clicking on or mousing-over another Widget chained to the attached Widget will prevent
	/// the attached Widget from defocusing.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableChainedWidgetChecking { get; set; }

	/// <summary>
	/// Gets or sets the IInputButton that can be used to focus and defocus the Widget.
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
	/// Creates a new WidgetMouseFocusController.
	/// </summary>
	/// <param name="focusManager">The IFocusedWidgetManager that tracks which Widget is currently focused.</param>
	public WidgetMouseFocusController(IFocusedWidgetManager focusManager)
		: base(focusManager)
	{
		Focused += OnFocused;
		Defocused += OnDefocused;
	}

	/// <summary>
	/// Copies settings from the specified WidgetMouseFocusController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>]
	public void CopySettingsFrom(WidgetMouseFocusController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		EnableClickInsideToFocus = other.EnableClickInsideToFocus;
		EnableClickInsideToDefocus = other.EnableClickInsideToDefocus;
		EnableClickOutsideToDefocus = other.EnableClickOutsideToDefocus;
		EnableMouseEnterToFocus = other.EnableMouseEnterToFocus;
		EnableMouseLeaveToDefocus = other.EnableMouseLeaveToDefocus;
		EnableChainedWidgetChecking = other.EnableChainedWidgetChecking;
		MouseButton = other.MouseButton;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		widget.InputDeactivated += OnInputDeactivated;
		widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		widget.InputDeactivated -= OnInputDeactivated;
		widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when the attached Widget's input has been disabled.
	/// </summary>
	private void OnInputDeactivated(object? sender, EventArgs e)
	{
		if (IsFocused)
		{
			RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when the Widget becomes focused.
	/// </summary>
	private void OnFocused(object? sender, EventArgs e)
	{
		if (EnableClickOutsideToDefocus)
		{
			Widget.AfterFrameInput += OnCheckClickOutsideToDefocus;
		}
		if (EnableMouseLeaveToDefocus && EnableChainedWidgetChecking)
		{
			Widget.AfterFrameInput += OnCheckMouseLeaveToDefocus;
		}
	}

	/// <summary>
	/// Called when the Widget becomes unfocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		if (EnableClickOutsideToDefocus)
		{
			Widget.AfterFrameInput -= OnCheckClickOutsideToDefocus;
		}
		if (EnableMouseLeaveToDefocus && EnableChainedWidgetChecking)
		{
			Widget.AfterFrameInput -= OnCheckMouseLeaveToDefocus;
		}
	}

	/// <summary>
	/// Called when we should check to see if the player has clicked outside the widget to defocus it.
	/// </summary>
	private void OnCheckClickOutsideToDefocus(object? sender, EventArgs e)
	{
		if (EnableClickOutsideToDefocus && MouseButton.WasPressed && CanOutsideDefocus())
		{
			RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when we should check to see if the player has moved the mouse outside of the widget to defocus it.
	/// </summary>
	private void OnCheckMouseLeaveToDefocus(object? sender, EventArgs e)
	{
		if (EnableMouseLeaveToDefocus && EnableChainedWidgetChecking && CanOutsideDefocus())
		{
			RelinquishFocus();
		}
	}

	/// <summary>
	/// Returns whether the current mouse location is eligible for an outside click or mouse-leave defocus.
	/// </summary>
	private bool CanOutsideDefocus()
	{
		if (Widget.IsMouseOver)
		{
			return false;
		}
		if (EnableChainedWidgetChecking)
		{
			foreach (Widget chained in Widget.GetChainedWidgets(recursive: true))
			{
				if (chained.IsMouseOver)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		if (EnableMouseEnterToFocus)
		{
			if (!IsFocused && Widget.IsInputActive)
			{
				RequestFocus();
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal override void OnMouseLeft()
	{
		if (EnableMouseLeaveToDefocus && (!EnableChainedWidgetChecking || CanOutsideDefocus()) && IsFocused)
		{
			RelinquishFocus();
		}
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (!Widget.IsInputActive)
		{
			return;
		}
		if (!IsFocused)
		{
			if (EnableClickInsideToFocus)
			{
				RequestFocus();
			}
		}
		else if (EnableClickInsideToDefocus)
		{
			RelinquishFocus();
		}
	}
}
