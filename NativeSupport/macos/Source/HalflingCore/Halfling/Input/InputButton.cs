using System;

namespace Halfling.Input;

/// <summary>
/// Exposes the state of a single boolean input button.
/// </summary>
public abstract class InputButton : IInputButton, IInputEventSource
{
	private EventHandler<EventArgs>? e_pressed;

	private EventHandler<EventArgs>? e_released;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public abstract bool IsDown { get; }

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public abstract bool WasDown { get; }

	/// <summary>
	/// Gets whether this button was pressed between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public virtual bool WasPressed
	{
		get
		{
			if (IsDown)
			{
				return !WasDown;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this button was released between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public virtual bool WasReleased
	{
		get
		{
			if (!IsDown)
			{
				return WasDown;
			}
			return false;
		}
	}

	/// <summary>
	/// Invoked during InputManager.Poll() when IsDown switches from false to true.
	/// </summary>
	public event EventHandler<EventArgs> Pressed
	{
		add
		{
			bool register = e_pressed == null && e_released == null;
			e_pressed = (EventHandler<EventArgs>)Delegate.Combine(e_pressed, value);
			if (register && e_pressed != null)
			{
				((InputManager.IHiddenMethods)GetInputManager()).RegisterEventSource((IInputEventSource)this);
			}
		}
		remove
		{
			bool unregister = e_pressed != null && e_released == null;
			e_pressed = (EventHandler<EventArgs>)Delegate.Remove(e_pressed, value);
			if (unregister && e_pressed == null)
			{
				((InputManager.IHiddenMethods)GetInputManager()).UnregisterEventSource((IInputEventSource)this);
			}
		}
	}

	/// <summary>
	/// Invoked during InputManager.Poll( when IsDown switches from true to false.
	/// </summary>
	public event EventHandler<EventArgs> Released
	{
		add
		{
			bool register = e_released == null && e_pressed == null;
			e_released = (EventHandler<EventArgs>)Delegate.Combine(e_released, value);
			if (register && e_released != null)
			{
				((InputManager.IHiddenMethods)GetInputManager()).RegisterEventSource((IInputEventSource)this);
			}
		}
		remove
		{
			bool unregister = e_released != null && e_pressed == null;
			e_released = (EventHandler<EventArgs>)Delegate.Remove(e_released, value);
			if (unregister && e_released == null)
			{
				((InputManager.IHiddenMethods)GetInputManager()).UnregisterEventSource((IInputEventSource)this);
			}
		}
	}

	/// <summary>
	/// Invokes any input state changed events as needed.
	/// </summary>
	void IInputEventSource.InvokeEvents()
	{
		if (e_pressed != null && WasPressed)
		{
			e_pressed(this, EventArgs.Empty);
		}
		else if (e_released != null && WasReleased)
		{
			e_released(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected abstract InputManager GetInputManager();

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public static implicit operator bool(InputButton btn)
	{
		return btn.IsDown;
	}
}
