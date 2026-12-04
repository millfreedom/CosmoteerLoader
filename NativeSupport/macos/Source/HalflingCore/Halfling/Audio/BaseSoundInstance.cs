using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Extends the SoundInstance class to provide a typical implementation of some of its functionality.
/// </summary>
public abstract class BaseSoundInstance : SoundInstance
{
	/// <summary>
	/// Stores information about a position-specific callback.
	/// </summary>
	private readonly struct PosCallback : IComparable<PosCallback>
	{
		public readonly Time Position;

		public readonly EventHandler<EventArgs>? Callback;

		public readonly TaskCompletionSource<object?>? CompletionSource;

		public readonly bool RemoveAfterCalled;

		public PosCallback(Time position, EventHandler<EventArgs> callback, bool removeAfterCalled)
		{
			Position = position;
			Callback = callback;
			CompletionSource = null;
			RemoveAfterCalled = removeAfterCalled;
		}

		public PosCallback(Time position, TaskCompletionSource<object?> completionSource)
		{
			Position = position;
			Callback = null;
			CompletionSource = completionSource;
			RemoveAfterCalled = true;
		}

		public int CompareTo(PosCallback other)
		{
			return Position.CompareTo(other.Position);
		}
	}

	protected readonly Lock _lockObj = new Lock();

	private int _retainCount;

	private List<TaskCompletionSource<object?>>? _stoppedTasks;

	private List<PosCallback>? _posCallbacks;

	/// <summary>
	/// Invoked when this SoundInstance has been stopped, either because the Stop() method was manually called,
	/// or because it played to completion.
	/// </summary>
	public sealed override event EventHandler<EventArgs>? Stopped;

	/// <summary>
	/// Permanently stops this instance from playing.
	/// </summary>
	public sealed override void Stop()
	{
		using (_lockObj.EnterScope())
		{
			if (IsStopped)
			{
				return;
			}
			StopImpl();
			if (_stoppedTasks != null)
			{
				foreach (TaskCompletionSource<object> tcs in _stoppedTasks)
				{
					tcs.SetResult(null);
				}
				_stoppedTasks.Clear();
			}
			Stopped?.Invoke(this, EventArgs.Empty);
			if (_retainCount <= 0)
			{
				ReleaseToManager();
			}
		}
	}

	/// <summary>
	/// Increases the retain count of this instance by one. If the retain count is greater than zero
	/// when this instance stops, then it will immediately become available for reuse to represent future
	/// played sounds.
	/// </summary>
	public sealed override void Retain()
	{
		using (_lockObj.EnterScope())
		{
			_retainCount++;
		}
	}

	/// <summary>
	/// Decreases the retain count of this instance by one. If the retain count is lowered to zero
	/// after this instance stops, then it will immediately become available for reuse to represent future
	/// played sounds. The retain count cannot be lowered to less than zero.
	/// </summary>
	public sealed override void Release()
	{
		using (_lockObj.EnterScope())
		{
			if (_retainCount <= 0)
			{
				throw new InvalidOperationException("Cannot lower the retain count past zero.");
			}
			_retainCount--;
			if (_retainCount <= 0 && IsStopped)
			{
				ReleaseToManager();
			}
		}
	}

	/// <summary>
	/// Returns a Task that is completed when this instance has stopped playing.
	/// </summary>
	public sealed override Task UntilStopped()
	{
		if (IsStopped)
		{
			return Task.CompletedTask;
		}
		using (_lockObj.EnterScope())
		{
			if (_stoppedTasks == null)
			{
				_stoppedTasks = new List<TaskCompletionSource<object>>();
			}
			TaskCompletionSource<object> tcs = new TaskCompletionSource<object>();
			_stoppedTasks.Add(tcs);
			return tcs.Task;
		}
	}

	/// <summary>
	/// Adds a callback that will be invoked when this sound instance's position meets or passes the specified time.
	/// </summary>
	/// <param name="fireOnce">If true, then the callback will be invoked only once, even if this instance is looping or its position is moved to before the specified position.</param>
	public sealed override void AddPositionCallback(Time pos, EventHandler<EventArgs> callback, bool fireOnce = false)
	{
		if (_posCallbacks == null)
		{
			_posCallbacks = new List<PosCallback>();
		}
		PosCallback posCallback = new PosCallback(pos, callback, fireOnce);
		int insertIndex = _posCallbacks.BinarySearch(posCallback);
		if (insertIndex < 0)
		{
			insertIndex = ~insertIndex;
		}
		_posCallbacks.Insert(insertIndex, posCallback);
	}

	/// <summary>
	/// Returns a Task that is completed when this sound instance's position meets or passes the specified time.
	/// </summary>
	public sealed override Task UntilPosition(Time pos)
	{
		if (_posCallbacks == null)
		{
			_posCallbacks = new List<PosCallback>();
		}
		TaskCompletionSource<object> completionSource = new TaskCompletionSource<object>();
		PosCallback posCallback = new PosCallback(pos, completionSource);
		int insertIndex = _posCallbacks.BinarySearch(posCallback);
		if (insertIndex < 0)
		{
			insertIndex = ~insertIndex;
		}
		_posCallbacks.Insert(insertIndex, posCallback);
		return completionSource.Task;
	}

	/// <summary>
	/// Should be implemented by derived classes to handle stopping.
	/// </summary>
	protected abstract void StopImpl();

	/// <summary>
	/// Releases this NullSoundInstance to the AudioManager.
	/// </summary>
	private void ReleaseToManager()
	{
		Stopped = null;
		if (_stoppedTasks != null)
		{
			foreach (TaskCompletionSource<object> tcs in _stoppedTasks)
			{
				tcs.SetCanceled();
			}
			_stoppedTasks.Clear();
		}
		if (_posCallbacks != null)
		{
			foreach (PosCallback posCallback in _posCallbacks)
			{
				posCallback.CompletionSource?.SetCanceled();
			}
			_posCallbacks.Clear();
		}
		ReleaseToManagerImpl();
	}

	/// <summary>
	/// Releases this NullSoundInstance to the AudioManager.
	/// </summary>
	protected abstract void ReleaseToManagerImpl();

	/// <summary>
	/// Invokes the position callbacks between the specified pos ranges.
	/// </summary>
	protected void InvokePositionCallbacks(Time prevPos, Time curPos)
	{
		if (_posCallbacks == null)
		{
			return;
		}
		if (curPos < prevPos)
		{
			InvokePositionCallbacks(prevPos, Time.MaxValue);
			InvokePositionCallbacks(Time.MinValue, curPos);
			return;
		}
		for (int i = 0; i < _posCallbacks.Count; i++)
		{
			PosCallback posCallback = _posCallbacks[i];
			if (posCallback.Position > prevPos && posCallback.Position <= curPos)
			{
				posCallback.Callback?.Invoke(this, EventArgs.Empty);
				posCallback.CompletionSource?.SetResult(null);
				if (posCallback.RemoveAfterCalled)
				{
					_posCallbacks.RemoveAt(i);
					i--;
				}
			}
		}
	}
}
