using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Halfling.Application;

/// <summary>
/// Implements a SynchronizationContext that queues up work items and only processes them once HandleQueue is called.
/// </summary>
public class QueueingSyncContext : SynchronizationContext
{
	/// <summary>
	/// Pairs a SendOrPostCallback with its state.
	/// </summary>
	private readonly struct PostInfo
	{
		private readonly Delegate _callback;

		private readonly object? _state;

		public PostInfo(SendOrPostCallback callback, object? state)
		{
			_callback = callback;
			_state = state;
		}

		public PostInfo(Action callback)
		{
			_callback = callback;
			_state = null;
		}

		public void Call()
		{
			if (_callback is SendOrPostCallback sopc)
			{
				sopc(_state);
			}
			else
			{
				((Action)_callback)();
			}
		}
	}

	private readonly ConcurrentQueue<PostInfo> _queue = new ConcurrentQueue<PostInfo>();

	/// <summary>
	/// When overridden in a derived class, dispatches an asynchronous message to a synchronization context.
	/// </summary>
	/// <param name="d">The <see cref="T:System.Threading.SendOrPostCallback" /> delegate to call.</param><param name="state">The object passed to the delegate.</param><filterpriority>2</filterpriority>
	public override void Post(SendOrPostCallback d, object? state)
	{
		_queue.Enqueue(new PostInfo(d, state));
	}

	/// <summary>
	/// Posts the specified action to be executed on the main thread.
	/// </summary>
	public void Post(Action action)
	{
		_queue.Enqueue(new PostInfo(action));
	}

	/// <summary>
	/// Should be called on the main thread to handle all queued work items.
	/// </summary>
	public void HandleQueue()
	{
		PostInfo postInfo;
		while (_queue.TryDequeue(out postInfo))
		{
			postInfo.Call();
		}
	}
}
