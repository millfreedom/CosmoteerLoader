using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Focus;

/// <summary>
/// Provides a flag indicating whether the attached Widget is focused and methods for requesting and relinquishing focus.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetFocusController : WidgetComponent, IFocusStateProvider
{
	private IFocusedWidgetManager p_focusManager;

	private ITrigger? p_toggleTrigger;

	private ITrigger? p_focusTrigger;

	private ITrigger? p_defocusTrigger;

	/// <summary>
	/// Gets or sets the IFocusedWidgetManager that tracks which Widget is currently focused.
	/// </summary>
	public IFocusedWidgetManager FocusManager
	{
		get
		{
			return p_focusManager;
		}
		[MemberNotNull("p_focusManager")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_focusManager)
			{
				if (p_focusManager != null)
				{
					WeakEventHandler.Unsubscribe<IFocusedWidgetManager, ValueChangedEventArgs<Widget>>(p_focusManager, "FocusedWidgetChanged", OnFocusedWidgetChanged);
				}
				p_focusManager = value;
				WeakEventHandler.Subscribe<IFocusedWidgetManager, ValueChangedEventArgs<Widget>>(p_focusManager, "FocusedWidgetChanged", OnFocusedWidgetChanged);
				IsFocused = Widget != null && FocusManager.FocusedWidget == Widget;
			}
		}
	}

	/// <summary>
	/// Gets or sets the trigger that can be used to toggle the focus of this Widget on or off.
	/// </summary>
	public ITrigger? ToggleTrigger
	{
		get
		{
			return p_toggleTrigger;
		}
		set
		{
			if (value != p_toggleTrigger)
			{
				if (p_toggleTrigger != null)
				{
					WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(p_toggleTrigger, "Triggered", OnToggleTriggerActivated);
				}
				p_toggleTrigger = value;
				if (p_toggleTrigger != null)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(p_toggleTrigger, "Triggered", OnToggleTriggerActivated);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the trigger that can be used to focus the Widget.
	/// </summary>
	public ITrigger? FocusTrigger
	{
		get
		{
			return p_focusTrigger;
		}
		set
		{
			if (value != p_focusTrigger)
			{
				if (p_focusTrigger != null)
				{
					WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(p_focusTrigger, "Triggered", OnFocusTriggerActivated);
				}
				p_focusTrigger = value;
				if (p_focusTrigger != null)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(p_focusTrigger, "Triggered", OnFocusTriggerActivated);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the trigger that can be used to defocus the Widget.
	/// </summary>
	public ITrigger? DefocusTrigger
	{
		get
		{
			return p_defocusTrigger;
		}
		set
		{
			if (value != p_defocusTrigger)
			{
				if (p_defocusTrigger != null)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(p_defocusTrigger, "Triggered", OnDefocusTriggerActivated);
				}
				p_defocusTrigger = value;
				if (p_defocusTrigger != null)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(p_defocusTrigger, "Triggered", OnDefocusTriggerActivated);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether the Widget is currently focused.
	/// </summary>
	public bool IsFocused
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					Focused?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					Defocused?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Invoked when the Widget has become focused.
	/// </summary>
	public event EventHandler<EventArgs>? Focused;

	/// <summary>
	/// Invoked when the Widget has become defocused.
	/// </summary>
	public event EventHandler<EventArgs>? Defocused;

	/// <summary>
	/// Creates a new WidgetFocusController.
	/// </summary>
	/// <param name="focusManager">The IFocusedWidgetManager that tracks which Widget is currently focused.</param>
	public WidgetFocusController(IFocusedWidgetManager focusManager)
	{
		if (focusManager == null)
		{
			throw new ArgumentNullException("focusManager");
		}
		FocusManager = focusManager;
	}

	/// <summary>
	/// Requests from the focus manager that the attached Widget be focused.
	/// </summary>
	/// <returns>Whether the attached Widget is now focused.</returns>
	public bool RequestFocus()
	{
		if (Widget == null)
		{
			throw new InvalidOperationException("Cannot request focus when no Widget is attached.");
		}
		if (!Widget.IsInputActive)
		{
			throw new InvalidOperationException("Cannot request focus when the attached Widget is not input-enabled.");
		}
		return FocusManager.RequestFocus(Widget);
	}

	/// <summary>
	/// Requests from the focus manager that the focus on the attached Widget be relinquished.
	/// </summary>
	public void RelinquishFocus()
	{
		if (Widget == null)
		{
			throw new InvalidOperationException("Cannot relinquish focus when no Widget is attached.");
		}
		if (IsFocused)
		{
			FocusManager.RelinquishFocus();
		}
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
		RelinquishFocus();
	}

	/// <summary>
	/// Called when the attached Widget becomes input-disabled.
	/// </summary>
	private void OnInputDeactivated(object? sender, EventArgs e)
	{
		RelinquishFocus();
	}

	/// <summary>
	/// Called when the currently-focused Widget has changed.
	/// </summary>
	private void OnFocusedWidgetChanged(object? sender, ValueChangedEventArgs<Widget> e)
	{
		IsFocused = Widget != null && FocusManager.FocusedWidget == Widget;
	}

	/// <summary>
	/// Called when the toggle trigger has been triggered.
	/// </summary>
	private void OnToggleTriggerActivated(object? sender, EventArgs e)
	{
		if (IsFocused)
		{
			RelinquishFocus();
		}
		else
		{
			RequestFocus();
		}
	}

	/// <summary>
	/// Called when the focus trigger has been triggered.
	/// </summary>
	private void OnFocusTriggerActivated(object? sender, EventArgs e)
	{
		RequestFocus();
	}

	/// <summary>
	/// Called when the defocus trigger has been triggered.
	/// </summary>
	private void OnDefocusTriggerActivated(object? sender, EventArgs e)
	{
		RelinquishFocus();
	}
}
