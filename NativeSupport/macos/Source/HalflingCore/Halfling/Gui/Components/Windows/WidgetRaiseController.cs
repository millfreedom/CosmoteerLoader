using System;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Windows;

/// <summary>
/// Causes that attached Widget to be raised to the front of its parent when it is clicked.
/// If the attached Widget's parent is not IChildRaiseable, then this WidgetRaiseController component will have no effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetRaiseController : WidgetComponent
{
	/// <summary>
	/// Gets or sets the mouse IInputButton that will cause the Widget to be raised.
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
			if (IsActive)
			{
				Widget?.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
			field = value;
			if (IsActive)
			{
				Widget?.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Copies settings from the specified WidgetRaiseController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetRaiseController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		return OnMouseStayed(ref childReacted);
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseStayed(ref bool childReacted)
	{
		if (Widget.IsInputActive)
		{
			return Widget.Parent is IChildRaiseable;
		}
		return false;
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (Widget.Parent is IChildRaiseable raiseable && Widget.IsInputActive)
		{
			raiseable.RaiseToFront(Widget);
		}
	}
}
