using System;
using System.Diagnostics;
using System.Threading;

namespace Halfling.Timing;

/// <summary>
/// Extends the Clock class to support advancing time with real-world time.
/// </summary>
public class RealTimeClock : Clock
{
	private TimeSpan _lastStopwatchTime;

	private readonly Stopwatch _stopwatch;

	private readonly Lock _lockObj = new Lock();

	private bool _disposed;

	/// <summary>
	/// Creates a new RealTimeClock.
	/// </summary>
	public RealTimeClock()
	{
		_stopwatch = Stopwatch.StartNew();
		_lastStopwatchTime = _stopwatch.Elapsed;
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this RealTimeClock.
	/// </summary>
	protected override void Dispose(bool disposing)
	{
		using (_lockObj.EnterScope())
		{
			if (!_disposed)
			{
				if (disposing)
				{
					_stopwatch.Stop();
				}
				_disposed = true;
			}
		}
		base.Dispose(disposing);
	}

	/// <summary>
	/// Advances the time of this clock by the amount of real-world time that has passed since the last call to AdvanceRealTime().
	/// </summary>
	public void AdvanceRealTime()
	{
		TimeSpan stopwatchTime = _stopwatch.Elapsed;
		Advance(stopwatchTime - _lastStopwatchTime);
		_lastStopwatchTime = stopwatchTime;
	}

	/// <summary>
	/// Restarts measurement of the current frame's elapsed time as of the call to this method.
	/// </summary>
	public void ResetThisFrameElapsedTime()
	{
		_lastStopwatchTime = _stopwatch.Elapsed;
	}
}
