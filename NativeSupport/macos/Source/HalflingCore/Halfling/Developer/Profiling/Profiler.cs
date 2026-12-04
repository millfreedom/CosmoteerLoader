using System;
using System.Collections.Generic;
using System.Diagnostics;
using Halfling.Graphics;

namespace Halfling.Developer.Profiling;

/// <summary>
/// Records time samples and displays graphs and visualizations of them to the developer.
/// </summary>
public static class Profiler
{
	private static readonly Stopwatch _stopwatch = new Stopwatch();

	private static List<Sample> _currentSamples = new List<Sample>();

	private static List<Sample> _prevFrameSamples = new List<Sample>();

	private static readonly Stack<Sample> _sampleStack = new Stack<Sample>();

	private static bool _frameStarted;

	private static TimeSpan _totalPrevFrameTime;

	/// <summary>
	/// Outputs the profiling info for the previous frame.
	/// </summary>
	/// <param name="samples">A queue that will be filled with the profiling samples from the previous frame.</param>
	/// <param name="totalFrameTime">The total duration of the previous frame.</param>
	public static void GetLastFrameProfilingInfo(Queue<Sample?> samples, out TimeSpan totalFrameTime)
	{
		if (samples == null)
		{
			throw new ArgumentNullException("samples");
		}
		for (int i = 0; i < _prevFrameSamples.Count; i++)
		{
			samples.Enqueue(_prevFrameSamples[i]);
		}
		totalFrameTime = _totalPrevFrameTime;
	}

	/// <summary>
	/// Begins a profiler frame. Must have a matching EndFrame() call.
	/// </summary>
	[Conditional("PROFILER")]
	public static void BeginFrame()
	{
		if (_frameStarted)
		{
			throw new InvalidOperationException("Frame has already begun.");
		}
		_frameStarted = true;
		_stopwatch.Restart();
	}

	/// <summary>
	/// Ends a profiler frame begun with a call to BeginFrame().
	/// </summary>
	[Conditional("PROFILER")]
	public static void EndFrame()
	{
		if (!_frameStarted)
		{
			throw new InvalidOperationException("Frame has not begun.");
		}
		if (_sampleStack.Count > 0)
		{
			throw new InvalidOperationException("Too many BeginSample() calls made without enough EndSample() calls to match.");
		}
		_stopwatch.Stop();
		_totalPrevFrameTime = _stopwatch.Elapsed;
		List<Sample> samples = _currentSamples;
		_currentSamples = _prevFrameSamples;
		_prevFrameSamples = samples;
		_currentSamples.Clear();
		_frameStarted = false;
	}

	/// <summary>
	/// Begins a single time sample. Must have a matching EndSample() call.
	/// </summary>
	[Conditional("PROFILER")]
	public static void BeginSample(string name, Color? color = null)
	{
		if (!_stopwatch.IsRunning)
		{
			return;
		}
		_stopwatch.Stop();
		try
		{
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			Color c = color ?? ((_sampleStack.Count > 0) ? _sampleStack.Peek().Color : Color.White);
			Sample parentSample = ((_sampleStack.Count > 0) ? _sampleStack.Peek() : null);
			Sample sample = new Sample(parentSample, _stopwatch.Elapsed, name, c);
			_sampleStack.Push(sample);
			_currentSamples.Add(sample);
		}
		finally
		{
			_stopwatch.Start();
		}
	}

	/// <summary>
	/// Ends a single time sample begun with a call to BeginSample().
	/// </summary>
	[Conditional("PROFILER")]
	public static void EndSample()
	{
		if (!_stopwatch.IsRunning)
		{
			return;
		}
		_stopwatch.Stop();
		try
		{
			if (_sampleStack.Count == 0)
			{
				throw new InvalidOperationException("Too many calls to EndSample().");
			}
			Sample sample = _sampleStack.Pop();
			sample.EndTime = _stopwatch.Elapsed;
		}
		finally
		{
			_stopwatch.Start();
		}
	}

	/// <summary>
	/// Temporarily pauses profiling and prevents any samples from being collected.
	/// </summary>
	[Conditional("PROFILER")]
	public static void PauseProfiling()
	{
		_stopwatch.Stop();
	}

	/// <summary>
	/// Resumes profiling after being temporarily paused by calling PauseProfiling.
	/// </summary>
	[Conditional("PROFILER")]
	public static void ResumeProfiling()
	{
		_stopwatch.Start();
	}
}
