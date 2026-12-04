using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Halfling.Collections;
using Halfling.Pooling;

namespace Halfling.Async;

/// <summary>
/// Manages a collection of ongoing tasks, each of which has a target value that will be completed once another value reaches it.
/// As the tasks' counters are incremented, any task whose counter reaches its target count is completed.
/// </summary>
public class UntilValueTaskQueue<TValue> where TValue : IAdditionOperators<TValue, TValue, TValue>, new()
{
	/// <summary>
	/// A queue of multiple tasks, each with the same value.
	/// </summary>
	private class TaskQueue : IDisposable
	{
		/// <summary>
		/// The target value that, once reached, will cause the contained completion sources to be executed.
		/// </summary>
		public TValue TargetValue { get; private set; }

		/// <summary>
		/// The queue of completion sources to be completed in-order once the target value is reached.
		/// </summary>
		public Queue<TaskCompletionSource<object?>> CompletionSources { get; } = new Queue<TaskCompletionSource<object>>();

		/// <summary>
		/// Initializes the object pool.
		/// </summary>
		static TaskQueue()
		{
			ObjectPool<TaskQueue>.Allocator = () => new TaskQueue();
		}

		/// <summary>
		/// Private constructor to enforce Alloc() pattern.
		/// </summary>
		private TaskQueue()
		{
		}

		/// <summary>
		/// Allocates a new TaskQueue from the pool of unused queues, or creates one if necessary.
		/// Initializes it with the specified target value.
		/// </summary>
		public static TaskQueue Alloc(TValue targetValue)
		{
			TaskQueue ret = ObjectPool<TaskQueue>.Alloc();
			ret.TargetValue = targetValue;
			return ret;
		}

		/// <summary>
		/// Clears this TaskQueue and returns it to the pool of unused queues.
		/// </summary>
		public void Dispose()
		{
			CompletionSources.Clear();
			ObjectPool<TaskQueue>.Recycle(this);
		}
	}

	/// <summary>
	/// Compares TaskQueue objects.
	/// </summary>
	private class TaskQueueComparer : IComparer<TaskQueue>
	{
		private readonly IComparer<TValue> _valueComparer;

		public TaskQueueComparer(IComparer<TValue> valueComparer)
		{
			_valueComparer = valueComparer;
		}

		public int Compare(TaskQueue? x, TaskQueue? y)
		{
			return _valueComparer.Compare(x.TargetValue, y.TargetValue);
		}
	}

	private readonly IComparer<TValue> _comparer;

	private readonly MinQueue<TaskQueue> _tasks;

	private readonly Dictionary<TValue, TaskQueue> _tasksByTargetValue;

	private TValue _value = new TValue();

	/// <summary>
	/// Gets or sets the current value.
	/// When setting this property, any tasks whose target value is less than or equal to
	/// the new value of this property will be instantly completed.
	/// </summary>
	public TValue Value
	{
		get
		{
			return _value;
		}
		set
		{
			lock (_tasks)
			{
				_value = value;
				while (_tasks.Count > 0 && _comparer.Compare(_tasks.Peek().TargetValue, _value) <= 0)
				{
					TaskQueue tq = _tasks.Dequeue();
					while (tq.CompletionSources.Count > 0)
					{
						tq.CompletionSources.Dequeue().SetResult(null);
					}
					bool removed = _tasksByTargetValue.Remove(tq.TargetValue);
					tq.Dispose();
				}
			}
		}
	}

	/// <summary>
	/// Gets the number of Tasks in the queue.
	/// </summary>
	public int Count => _tasks.Count;

	/// <summary>
	/// Creates a new UntilValueTaskQueue that uses the default comparer and equality comparer for TValue.
	/// </summary>
	public UntilValueTaskQueue()
	{
		_comparer = Comparer<TValue>.Default;
		_tasks = new MinQueue<TaskQueue>(new TaskQueueComparer(_comparer));
		_tasksByTargetValue = new Dictionary<TValue, TaskQueue>();
	}

	/// <summary>
	/// Creates a new UntilValueTaskQueue that uses the specified comparer and equality comparer.
	/// </summary>
	public UntilValueTaskQueue(IComparer<TValue> comparer, IEqualityComparer<TValue> equalityComparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		if (equalityComparer == null)
		{
			throw new ArgumentNullException("equalityComparer");
		}
		_comparer = comparer;
		_tasks = new MinQueue<TaskQueue>(new TaskQueueComparer(comparer));
		_tasksByTargetValue = new Dictionary<TValue, TaskQueue>(equalityComparer);
	}

	/// <summary>
	/// Creates and returns a new Task that will be completed once the current Value exceeds the specified value.
	/// </summary>
	/// <remarks>
	/// If the value parameter is less than the current value, then the returned task will already be completed.
	/// </remarks>
	public Task UntilValue(TValue value)
	{
		lock (_tasks)
		{
			if (_comparer.Compare(value, Value) <= 0)
			{
				return Task.CompletedTask;
			}
			if (!_tasksByTargetValue.TryGetValue(value, out TaskQueue tq))
			{
				tq = TaskQueue.Alloc(value);
				_tasks.Enqueue(tq);
				_tasksByTargetValue.Add(value, tq);
			}
			TaskCompletionSource<object> tsc = new TaskCompletionSource<object>();
			tq.CompletionSources.Enqueue(tsc);
			return tsc.Task;
		}
	}

	/// <summary>
	/// Creates and returns a new Task that will be completed once the current Value has been increased by the specified deltaValue.
	/// </summary>
	/// <remarks>
	/// If the value parameter is less than the current value, then the returned task will already be completed.
	/// </remarks>
	public Task UntilDelta(TValue deltaValue)
	{
		return UntilValue(_value + deltaValue);
	}

	/// <summary>
	/// Cancels all uncompleted tasks that were created by this UntilDoubleTaskQueue.
	/// </summary>
	public void CancelAll()
	{
		lock (_tasks)
		{
			while (_tasks.Count > 0)
			{
				TaskQueue tq = _tasks.Dequeue();
				while (tq.CompletionSources.Count > 0)
				{
					tq.CompletionSources.Dequeue().SetCanceled();
				}
				bool removed = _tasksByTargetValue.Remove(tq.TargetValue);
				tq.Dispose();
			}
		}
	}
}
