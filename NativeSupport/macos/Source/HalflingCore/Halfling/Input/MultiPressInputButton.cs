using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Timing;

namespace Halfling.Input;

/// <summary>
/// Implements InputButton by requiring another InputButton be pressed multiple times.
/// </summary>
public class MultiPressInputButton : InputButton
{
	private readonly InputManager _im;

	private readonly IInputButton _input;

	private readonly Clock _clock;

	private readonly IInput2Axis<int>? _mouseLocation;

	private Time _lastPressTime;

	private IntVector2 _lastMouseLoc;

	private int _pressCount;

	/// <summary>
	/// Gets or sets the number of presses of the wrapped input button that are required
	/// for this MultPressInputButton to be considered pressed.
	/// The default value is 2.
	/// </summary>
	public int PressesRequired { get; set; } = 2;

	/// <summary>
	/// Gets or sets the maximum amount of time that can elapse between presses of the wrapped
	/// input button for this MultiPressInputButton to be considered pressed.
	/// The default value is 0.5.
	/// </summary>
	public Time MaxPressInterval { get; set; } = 0.5f;

	/// <summary>
	/// Gets or sets the maximum amount that the mouse location can move and still register multiple presses.
	/// </summary>
	public float MaxMouseLocationDelta { get; set; } = 2f;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown
	{
		get
		{
			if (_input.IsDown)
			{
				return _pressCount >= PressesRequired;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown
	{
		get
		{
			if (_input.WasDown)
			{
				return _pressCount >= PressesRequired;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new MultiPressInputButton that listens for multiple presses of the specified input.
	/// </summary>
	/// <param name="clock">The Clock used to judge the timing between presses.</param>
	/// <param name="mouseLoc">The object that provides the mouse location, or null if mouse location shouldn't be checked.</param>
	public MultiPressInputButton(InputManager im, IInputButton input, Clock clock, IInput2Axis<int>? mouseLoc = null)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		if (clock == null)
		{
			throw new ArgumentNullException("clock");
		}
		_im = im;
		_input = input;
		_clock = clock;
		_mouseLocation = mouseLoc;
		WeakEventHandler.Subscribe<IInputButton, EventArgs>(_input, "Pressed", OnInputPressed);
	}

	/// <summary>
	/// Resets the number of presses that have been tracked so far.
	/// </summary>
	public void ResetPresses()
	{
		_pressCount = 0;
	}

	/// <summary>
	/// Called when the underlying input object is pressed.
	/// </summary>
	private void OnInputPressed(object? sender, EventArgs e)
	{
		if (_clock.Time <= _lastPressTime + MaxPressInterval && GetMouseLocationDelta() <= MaxMouseLocationDelta)
		{
			_pressCount++;
		}
		else
		{
			_pressCount = 1;
		}
		_lastPressTime = _clock.Time;
		if (_mouseLocation != null)
		{
			_lastMouseLoc = new IntVector2(_mouseLocation.X.Value, _mouseLocation.Y.Value);
		}
	}

	/// <summary>
	/// Returns the difference between the current mouse location and the previous mouse location.
	/// </summary>
	private float GetMouseLocationDelta()
	{
		if (_mouseLocation != null)
		{
			return new Vector2(_mouseLocation.X.Value, _mouseLocation.Y.Value).DistanceTo((Vector2)_lastMouseLoc);
		}
		return float.MinValue;
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
