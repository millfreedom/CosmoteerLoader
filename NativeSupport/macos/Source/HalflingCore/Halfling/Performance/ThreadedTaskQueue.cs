using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Pooling;

namespace Halfling.Performance;

/// <summary>
/// Executes a queue of tasks on one or more background threads.
/// </summary>
public class ThreadedTaskQueue : IDisposable
{
	/// <summary>
	/// Provides type-neutral access to a TaskCompletionSource.
	/// </summary>
	private interface ITaskCompletionSource
	{
		void SetResult(object? result);

		void SetCanceled();

		void SetException(Exception e);
	}

	/// <summary>
	/// Wraps a TaskCompletionSource object so that it implements the ITaskCompletionSource interface.
	/// </summary>
	private class TaskCompletionSourceWrapper<T> : ITaskCompletionSource
	{
		private readonly TaskCompletionSource<T> _tcs;

		public TaskCompletionSourceWrapper(TaskCompletionSource<T> tcs)
		{
			_tcs = tcs;
		}

		public void SetResult(object? result)
		{
			_tcs.SetResult((T)result);
		}

		public void SetCanceled()
		{
			_tcs.SetCanceled();
		}

		public void SetException(Exception e)
		{
			_tcs.SetException(e);
		}
	}

	/// <summary>
	/// Stores information about a specific task in the queue.
	/// </summary>
	private readonly struct QueuedTask(Delegate callback, ITaskCompletionSource? completionSource)
	{
		public readonly Delegate Callback = callback;

		public readonly ITaskCompletionSource? CompletionSource = completionSource;
	}

	private readonly SortedDictionary<int, TempQueue<QueuedTask>> _queues = new SortedDictionary<int, TempQueue<QueuedTask>>();

	private readonly Thread[] _threads;

	private volatile Semaphore? _semaphore = new Semaphore(0, int.MaxValue);

	private bool _disposed;

	/// <summary>
	/// Gets the number of background threads that are used to execute tasks.
	/// </summary>
	public int ThreadCount => _threads.Length;

	/// <summary>
	/// Returns whether there are any tasks queued.
	/// </summary>
	public bool HasQueuedTasks
	{
		get
		{
			lock (_queues)
			{
				return _queues.Count > 0;
			}
		}
	}

	/// <summary>
	/// Gets whether the currently-running tasks are being aborted.
	/// Running tasks should monitor this property and end themselves when it becomes true.
	/// </summary>
	public bool IsAborting => _disposed;

	/// <summary>
	/// Creates a new ThreadedTaskQueue that uses the specified number of background threads to process tasks.
	/// </summary>
	public ThreadedTaskQueue(int threads, ThreadPriority priority = ThreadPriority.Normal)
	{
		if (threads <= 0)
		{
			throw new ArgumentOutOfRangeException("threads");
		}
		_threads = new Thread[threads];
		for (int i = 0; i < threads; i++)
		{
			Thread t = new Thread(WorkerThread);
			t.IsBackground = true;
			t.Priority = priority;
			t.Name = "Threaded Task Queue";
			t.Start();
			_threads[i] = t;
		}
	}

	/// <summary>
	/// Aborts all of the background threads and empties the task queue.
	/// Will not return until all tasks have stopped executing.
	/// </summary>
	void IDisposable.Dispose()
	{
		Dispose(wait: true);
	}

	/// <summary>
	/// Aborts all of the background threads and empties the task queue.
	/// </summary>
	/// <param name="wait">If true, this method will not return until all tasks have stopped executing.</param>
	public void Dispose(bool wait)
	{
		_disposed = true;
		lock (_queues)
		{
			foreach (TempQueue<QueuedTask> queue in _queues.Values)
			{
				while (queue.Count > 0)
				{
					queue.Dequeue().CompletionSource?.SetCanceled();
				}
				queue.Dispose();
			}
			_queues.Clear();
		}
		Semaphore sem = _semaphore;
		_semaphore = null;
		for (int i = 0; i < _threads.Length; i++)
		{
			sem.Release();
		}
		for (int j = 0; j < _threads.Length; j++)
		{
			if (wait)
			{
				_threads[j].Join();
			}
			_threads[j] = null;
		}
		sem.Dispose();
	}

	/// <summary>
	/// Queues the specified action to be run on one of the background threads.
	/// </summary>
	/// <param name="priorityOrder">The priority of the task. Tasks with a lower number will generally be executed *before* tasks with a high number.</param>
	/// <returns>A Task object that will be completed when the specified action is finished executing.</returns>
	public Task<T> Run<T>(Func<ThreadedTaskQueue, T> action, int priorityOrder = 0)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("ThreadedTaskQueue");
		}
		TaskCompletionSource<T> tcs = new TaskCompletionSource<T>();
		TaskCompletionSourceWrapper<T> wrapper = new TaskCompletionSourceWrapper<T>(tcs);
		lock (_queues)
		{
			if (!_queues.TryGetValue(priorityOrder, out TempQueue<QueuedTask> queue))
			{
				_queues.Add(priorityOrder, queue = TempQueue<QueuedTask>.Alloc());
			}
			queue.Enqueue(new QueuedTask(action, wrapper));
		}
		_semaphore.Release();
		return tcs.Task;
	}

	/// <summary>
	/// Queues the specified action to be run on one of the background threads.
	/// </summary>
	/// <param name="priorityOrder">The priority of the task. Tasks with a lower number will generally be executed *before* tasks with a high number.</param>
	/// <returns>A Task object that will be completed when the specified action is finished executing.</returns>
	public Task Run(Action<ThreadedTaskQueue> action, int priorityOrder = 0)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("ThreadedTaskQueue");
		}
		TaskCompletionSource<object> tcs = new TaskCompletionSource<object>();
		TaskCompletionSourceWrapper<object> wrapper = new TaskCompletionSourceWrapper<object>(tcs);
		lock (_queues)
		{
			if (!_queues.TryGetValue(priorityOrder, out TempQueue<QueuedTask> queue))
			{
				_queues.Add(priorityOrder, queue = TempQueue<QueuedTask>.Alloc());
			}
			queue.Enqueue(new QueuedTask(action, wrapper));
		}
		_semaphore.Release();
		return tcs.Task;
	}

	/// <summary>
	/// Queues the specified action to be run on one of the background threads.
	/// When a Task object is not required, this method is more memory-efficient than calling Run().
	/// </summary>
	/// <param name="priorityOrder">The priority of the task. Tasks with a lower number will generally be executed *before* tasks with a high number.</param>
	public void Post(Action<ThreadedTaskQueue> action, int priorityOrder = 0)
	{
		if (action == null)
		{
			throw new ArgumentNullException("action");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("ThreadedTaskQueue");
		}
		lock (_queues)
		{
			if (!_queues.TryGetValue(priorityOrder, out TempQueue<QueuedTask> queue))
			{
				_queues.Add(priorityOrder, queue = TempQueue<QueuedTask>.Alloc());
			}
			queue.Enqueue(new QueuedTask(action, null));
		}
		_semaphore.Release();
	}

	/// <summary>
	/// Runs a single thread that continuously pulls tasks from the queue and runs them.
	/// </summary>
	private void WorkerThread()
	{
		while (!IsAborting)
		{
			_semaphore?.WaitOne();
			if (IsAborting)
			{
				break;
			}
			QueuedTask queuedTask;
			lock (_queues)
			{
				using SortedDictionary<int, TempQueue<QueuedTask>>.Enumerator enumerator = _queues.GetEnumerator();
				enumerator.MoveNext();
				var (priority, queue) = enumerator.Current;
				queuedTask = queue.Dequeue();
				if (queue.Count == 0)
				{
					queue.Dispose();
					_queues.Remove(priority);
				}
			}
			try
			{
				object result = queuedTask.Callback.DynamicInvoke(this);
				if (IsAborting)
				{
					queuedTask.CompletionSource?.SetCanceled();
				}
				else
				{
					queuedTask.CompletionSource?.SetResult(result);
				}
			}
			catch (TaskCanceledException)
			{
				queuedTask.CompletionSource?.SetCanceled();
			}
			catch (ThreadAbortException)
			{
				queuedTask.CompletionSource?.SetCanceled();
			}
			catch (Exception exception)
			{
				queuedTask.CompletionSource?.SetException(exception);
			}
		}
	}
}
