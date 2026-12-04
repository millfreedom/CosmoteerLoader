using System;

namespace Halfling.Input;

/// <summary>
/// Exposes the state of a single float input axis.
/// </summary>
public abstract class InputAxis : IInputAxis<float>, IInputEventSource
{
	private EventHandler<EventArgs>? e_changed;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public abstract float Value { get; }

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public abstract float PrevValue { get; }

	/// <summary>
	/// Gets the signed amount by which the value of this axis changed between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public float Delta => Value - PrevValue;

	/// <summary>
	/// Invoked during InputManager.Poll() when the Value changes.
	/// </summary>
	public event EventHandler<EventArgs> Changed
	{
		add
		{
			bool register = e_changed == null;
			e_changed = (EventHandler<EventArgs>)Delegate.Combine(e_changed, value);
			if (register && e_changed != null)
			{
				((InputManager.IHiddenMethods)GetInputManager()).RegisterEventSource((IInputEventSource)this);
			}
		}
		remove
		{
			bool unregister = e_changed != null;
			e_changed = (EventHandler<EventArgs>)Delegate.Remove(e_changed, value);
			if (unregister && e_changed == null)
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
		if (e_changed != null && !Value.Equals(PrevValue))
		{
			e_changed(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns the InputManager for this InputAxis.
	/// </summary>
	protected abstract InputManager GetInputManager();

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public static implicit operator float(InputAxis axis)
	{
		if (axis == null)
		{
			throw new ArgumentNullException("axis");
		}
		return axis.Value;
	}
}
