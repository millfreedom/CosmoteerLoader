using System;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Exposes the state of 2 integer axises.
/// </summary>
public abstract class InputInt2Axis : IInputAxis<IntVector2>, IInputAxis<Vector2>, IInput2Axis<int>, IInput2Axis<float>, IInputEventSource
{
	private EventHandler<EventArgs>? e_changed;

	/// <summary>
	/// Gets the X axis or its value.
	/// </summary>
	public abstract InputIntAxis X { get; }

	/// <summary>
	/// Gets the Y axis or its value.
	/// </summary>
	public abstract InputIntAxis Y { get; }

	/// <summary>
	/// Gets the X axis.
	/// </summary>
	IInputAxis<int> IInput2Axis<int>.X => X;

	/// <summary>
	/// Gets the Y axis.
	/// </summary>
	IInputAxis<int> IInput2Axis<int>.Y => Y;

	/// <summary>
	/// Gets the X axis.
	/// </summary>
	IInputAxis<float> IInput2Axis<float>.X => X;

	/// <summary>
	/// Gets the Y axis.
	/// </summary>
	IInputAxis<float> IInput2Axis<float>.Y => Y;

	/// <summary>
	/// Gets the value of this 2D axis as of the latest call to InputManager.Poll().
	/// </summary>
	public virtual IntVector2 Value => new IntVector2(X, Y);

	/// <summary>
	/// Gets the value of this 2D axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public virtual IntVector2 PrevValue => new IntVector2(X.PrevValue, Y.PrevValue);

	/// <summary>
	/// Gets the signed amount by which the value of this 2Daxis changed between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public IntVector2 Delta => Value - PrevValue;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	Vector2 IInputAxis<Vector2>.Value => new Vector2(X, Y);

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	Vector2 IInputAxis<Vector2>.PrevValue => new Vector2(X.PrevValue, Y.PrevValue);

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
		if (e_changed != null && Value != PrevValue)
		{
			e_changed(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Gets the value of this 2D axis as of the latest call to InputManager.Poll().
	/// </summary>
	public static implicit operator IntVector2(InputInt2Axis axis)
	{
		if (axis == null)
		{
			throw new ArgumentNullException("axis");
		}
		return axis.Value;
	}

	/// <summary>
	/// Gets the value of this 2D axis as of the latest call to InputManager.Poll().
	/// </summary>
	public static implicit operator Vector2(InputInt2Axis axis)
	{
		if (axis == null)
		{
			throw new ArgumentNullException("axis");
		}
		return axis.Value;
	}

	/// <summary>
	/// Returns the InputManager for this InputInt2Axis.
	/// </summary>
	protected abstract InputManager GetInputManager();
}
