namespace Halfling.Timing;

/// <summary>
/// Controls the rate at which an action is repeated given a continuous condition.
/// Useful for repeating buttons and key presses.
/// </summary>
public class Repeater
{
	private bool _doReset = true;

	private bool _initTick = true;

	private Time _lastTime;

	/// <summary>
	/// Gets or sets the interval before the first action.
	/// </summary>
	public Time InitialInterval { get; set; }

	/// <summary>
	/// Gets or sets the interval between each action after the first.
	/// </summary>
	public Time RepeatInterval { get; set; }

	/// <summary>
	/// Creates a new Repeater.
	/// </summary>
	/// <param name="initInterval">Time before first the first action.</param>
	/// <param name="repeatInterval">Time between each action after the first.</param>
	public Repeater(Time initInterval, Time repeatInterval)
	{
		InitialInterval = initInterval;
		RepeatInterval = repeatInterval;
	}

	/// <summary>
	/// Checks to see if an action has occurred, and if so, returns true.
	/// </summary>
	/// <param name="time">The current time.</param>
	/// <returns>True if an action has occured, otherwise false.</returns>
	public bool Tick(Time time)
	{
		if (_doReset)
		{
			_lastTime = time;
			_doReset = false;
			return false;
		}
		if (_initTick)
		{
			if (time >= _lastTime + InitialInterval)
			{
				_lastTime = time;
				_initTick = false;
				return true;
			}
			return false;
		}
		if (time >= _lastTime + RepeatInterval)
		{
			_lastTime = time;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Resets this Repeater such that the next action will occur after the InitialInterval.
	/// </summary>
	public void Reset()
	{
		_doReset = true;
		_initTick = true;
		_lastTime = Time.Zero;
	}
}
