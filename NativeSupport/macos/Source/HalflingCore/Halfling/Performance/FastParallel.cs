using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Halfling.Platforms;
using Halfling.Pooling;
using Halfling.Windows;

namespace Halfling.Performance;

/// <summary>
/// A very fast parallel task processor with little overhead that keeps its threads spun up, constantly searching for tasks to run.
/// </summary>
public static class FastParallel
{
	/// <summary>
	/// Stores information needed to process a task in parallel.
	/// </summary>
	private class ParallelTask
	{
		public volatile int CurBatch;

		public int BatchCount;

		public volatile int PendingBatches;

		public volatile int RetainCount;

		public int BatchSize;

		public int FromInclusive;

		public int ToExclusive;

		public FastParallelAction? Body;

		public object? Data;

		public string? Name;

		public DataStack.StackData StackData;

		public SynchronizationContext? SyncContext;

		public readonly List<Exception> UnhandledExceptions = new List<Exception>();
	}

	/// <summary>
	/// What a thread is currently doing inside FastParallel.
	/// </summary>
	private enum CrumbState
	{
		/// <summary>Not inside FastParallel at all. (Only applies to threads that call For, not to the pool threads.)</summary>
		Outside,
		/// <summary>A pool thread is blocked waiting for Start() to be called.</summary>
		WorkerSleeping,
		/// <summary>A pool thread is spinning while looking for tasks to run.</summary>
		WorkerSpinning,
		/// <summary>A pool thread peeked a task that was already recycled and is spinning until it peeks something else.</summary>
		RetryingPeek,
		/// <summary>Running the body of a For call that only had a single batch and so was never enqueued as a task.</summary>
		RunningSingleBatch,
		/// <summary>The thread that called For is adding the task to the live pool.</summary>
		AddingToLive,
		/// <summary>The live pool was full and is being (or waiting to be) resized.</summary>
		ResizingLive,
		/// <summary>Running the body of a batch.</summary>
		RunningBatch,
		/// <summary>Finished a batch and either claiming the next one or moving on.</summary>
		FinishedBatch,
		/// <summary>Claimed the last batch and is spinning to take the task out of the live pool.</summary>
		RemovingFromLive,
		/// <summary>Putting back the other tasks that were taken out of the live pool while removing a task from it.</summary>
		PuttingBackLive,
		/// <summary>The thread that called For is spinning until all of the task's batches have finished.</summary>
		WaitingUntilFinished,
		/// <summary>A pool thread keeps peeking a task whose batches have all been claimed but that hasn't been removed from the live pool yet.</summary>
		WaitingForRemoval
	}

	/// <summary>
	/// Tracks what a single thread is currently doing inside FastParallel, for diagnosing freezes.
	/// Only written by its own thread, but can be read at any time by GetDebugState().
	/// </summary>
	private sealed class ThreadCrumb(Thread thread)
	{
		public readonly int ManagedThreadId = thread.ManagedThreadId;

		public readonly string? ThreadName = thread.Name;

		public volatile CrumbState State;

		public ParallelTask? Task;

		public string? TaskName;

		public int Batch;

		public long StateStartTime = Environment.TickCount64;

		/// <summary>
		/// Sets what this thread is currently doing.
		/// </summary>
		public void Set(CrumbState state, ParallelTask? task, string? taskName, int batch)
		{
			Task = task;
			TaskName = taskName;
			Batch = batch;
			StateStartTime = Environment.TickCount64;
			State = state;
		}

		/// <summary>
		/// Returns the current values so that they can be restored after a nested For call.
		/// </summary>
		public CrumbSnapshot Save()
		{
			return new CrumbSnapshot(State, Task, TaskName, Batch, StateStartTime);
		}

		/// <summary>
		/// Restores the values returned by Save().
		/// </summary>
		public void Restore(in CrumbSnapshot snapshot)
		{
			Set(snapshot.State, snapshot.Task, snapshot.TaskName, snapshot.Batch);
			if (snapshot.State != CrumbState.Outside)
			{
				StateStartTime = snapshot.StateStartTime;
			}
		}
	}

	/// <summary>
	/// Cheaply detects when a spin loop that should normally finish almost immediately has instead been spinning for longer than
	/// SpinTimeout, and if so then fails loudly (with the state of every thread) instead of freezing forever.
	/// </summary>
	private struct SpinWatchdog
	{
		private const uint CHECK_INTERVAL = 256u;

		private const long MAX_CHECK_GAP_MS = 2000L;

		private uint _spins;

		private long _startTime;

		private long _lastCheckTime;

		/// <summary>
		/// Should be called once per iteration of the spin loop.
		/// </summary>
		/// <param name="description">Describes what the loop is doing, completing the sentence "FastParallel has spent more than X seconds ...".</param>
		public void OnSpin(string description)
		{
			if ((++_spins & 0xFF) == 0)
			{
				Check(description);
			}
		}

		/// <summary>
		/// The slow path of OnSpin(), kept separate so that OnSpin() itself stays tiny and inlineable.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void Check(string description)
		{
			long now = Environment.TickCount64;
			if (_startTime == 0L || now - _lastCheckTime > 2000)
			{
				_startTime = now;
			}
			else
			{
				TimeSpan timeout = SpinTimeout;
				if (timeout > TimeSpan.Zero && (double)(now - _startTime) >= timeout.TotalMilliseconds)
				{
					if (!IsAnyBodyRunning() && !Debugger.IsAttached)
					{
						throw new TimeoutException($"FastParallel has spent more than {timeout.TotalSeconds:n0} seconds {description}.\n{GetDebugState()}");
					}
					_startTime = now;
				}
			}
			_lastCheckTime = now;
		}

		/// <summary>
		/// Returns whether any thread is currently executing a body callback.
		/// </summary>
		private static bool IsAnyBodyRunning()
		{
			ThreadCrumb[] s_allCrumbs = FastParallel.s_allCrumbs;
			foreach (ThreadCrumb crumb in s_allCrumbs)
			{
				CrumbState state = crumb.State;
				if ((state == CrumbState.RunningSingleBatch || state == CrumbState.RunningBatch) ? true : false)
				{
					return true;
				}
			}
			return false;
		}
	}

	private readonly record struct CrumbSnapshot(CrumbState State, ParallelTask? Task, string? TaskName, int Batch, long StateStartTime);

	public record struct ProfilerTask(string? Name, int JobCount, int BatchSize, TimeSpan Start, TimeSpan End, TimeSpan Overhead1End, TimeSpan Overhead2Start);

	public record struct ProfilerThreadInterval(TimeSpan Start, TimeSpan End);

	private static volatile FixedSizePool<ParallelTask> s_liveTasks;

	private static readonly ReaderWriterLockSlim s_resizeLock;

	private static readonly EventWaitHandle s_wait;

	private static bool s_createdThreads;

	private static readonly Stopwatch s_profilerSW;

	private static readonly List<ProfilerTask> s_profilerTasks;

	private static ProfilerThreadInterval[]? s_profilerThreadWakeTimes;

	private static List<ProfilerThreadInterval>[]? s_profilerThreadJobs;

	[ThreadStatic]
	private static ThreadCrumb? s_crumb;

	private static volatile ThreadCrumb[] s_allCrumbs;

	private static readonly Lock s_allCrumbsLock;

	private static volatile bool p_isRunning;

	[CompilerGenerated]
	private static TimeSpan SpinTimeout__BackingField;

	/// <summary>
	/// Gets or sets the number of threads to use for executing tasks, in addition to the main calling thread.
	/// This must be set before calling Start() for the first time. The default is the number of physical cores (not logical/hyper-threading cores) minus one.
	/// </summary>
	public static int ThreadCount
	{
		get;
		set
		{
			if (s_createdThreads)
			{
				throw new InvalidOperationException("Cannot set ThreadCount after Start() has already been called.");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets whether the threads are running and ready to execute tasks.
	/// </summary>
	public static bool IsRunning
	{
		get
		{
			return p_isRunning;
		}
		private set
		{
			p_isRunning = value;
		}
	}

	/// <summary>
	/// Gets or sets whether profiling should be enabled.
	/// </summary>
	public static bool EnableProfiling { get; set; }

	/// <summary>
	/// Gets or sets how long any of the internal spin loops (which should normally finish almost immediately) are allowed to spin
	/// before a TimeoutException containing the debug state is thrown instead of freezing forever. Zero or negative disables the timeout.
	/// The timeout never expires while any thread is inside of a body callback, so a body is allowed to take as long as it wants.
	/// </summary>
	public static TimeSpan SpinTimeout
	{
		[CompilerGenerated]
		get
		{
			return SpinTimeout__BackingField;
		}
		[CompilerGenerated]
		set
		{
			SpinTimeout__BackingField = value;
		}
	}

	/// <summary>
	/// Static initializer.
	/// </summary>
	static FastParallel()
	{
		s_liveTasks = new FixedSizePool<ParallelTask>(8);
		s_resizeLock = new ReaderWriterLockSlim();
		s_wait = new EventWaitHandle(initialState: false, EventResetMode.ManualReset);
		s_profilerSW = new Stopwatch();
		s_profilerTasks = new List<ProfilerTask>();
		s_allCrumbs = Array.Empty<ThreadCrumb>();
		s_allCrumbsLock = new Lock();
		SpinTimeout__BackingField = TimeSpan.FromSeconds(15L);
		ObjectPool<ParallelTask>.Allocator = () => new ParallelTask();
		SystemInfo sysInfo = ((App.Platform != null) ? App.Platform.GetSystemInfo() : null);
		if (sysInfo != null && sysInfo.PhysicalCores > 0)
		{
			ThreadCount = sysInfo.PhysicalCores - 1;
		}
		else
		{
			ThreadCount = Environment.ProcessorCount - 1;
		}
	}

	/// <summary>
	/// Starts running the threads, allowing them to execute tasks.
	/// </summary>
	public static void Start()
	{
		if (IsRunning)
		{
			throw new InvalidOperationException("FastParallel is already running.");
		}
		if (!s_createdThreads)
		{
			s_profilerThreadJobs = new List<ProfilerThreadInterval>[ThreadCount + 1];
			s_profilerThreadJobs[0] = new List<ProfilerThreadInterval>();
			s_profilerThreadWakeTimes = new ProfilerThreadInterval[ThreadCount + 1];
			for (int i = 0; i < ThreadCount; i++)
			{
				int arrayIndex = i + 1;
				s_profilerThreadJobs[arrayIndex] = new List<ProfilerThreadInterval>();
				Thread thread = new Thread(() =>
				{
					RunThread(s_profilerThreadJobs[arrayIndex], ref s_profilerThreadWakeTimes[arrayIndex]);
				});
				thread.IsBackground = true;
				if (!Platform.IsProton)
				{
					thread.Priority = ThreadPriority.Lowest;
				}
				thread.Name = "FastParallel Pool";
				thread.Start();
			}
			s_createdThreads = true;
		}
		if (EnableProfiling)
		{
			s_profilerTasks.Clear();
			for (int i2 = 0; i2 < s_profilerThreadWakeTimes.Length; i2++)
			{
				s_profilerThreadWakeTimes[i2] = default;
			}
			List<ProfilerThreadInterval>[] array = s_profilerThreadJobs;
			foreach (List<ProfilerThreadInterval> list in array)
			{
				list.Clear();
			}
			s_profilerSW.Restart();
		}
		IsRunning = true;
		s_wait.Set();
	}

	/// <summary>
	/// Stops running the threads, preventing them from executing tasks.
	/// </summary>
	public static void Stop()
	{
		if (!IsRunning)
		{
			throw new InvalidOperationException("FastParallel is not running.");
		}
		if (s_liveTasks.Count > 0)
		{
			throw new InvalidOperationException("Can't stop FastParallel while it is executing tasks.");
		}
		s_wait.Reset();
		IsRunning = false;
		s_profilerSW.Stop();
	}

	/// <summary>
	/// Executes a for loop in parallel.
	/// </summary>
	/// <param name="fromInclusive">The first index to be executed.</param>
	/// <param name="toExclusive">The index after the last index to be executed.</param>
	/// <param name="body">The callback to be executed for each range of indexes.</param>
	/// <param name="data">Optional data to pass to the body callback.</param>
	/// <param name="copyStackData">If true, then the current DataStack will be copied to all parallel threads.</param>
	/// <param name="batchSize">The number of elements in each batch sent for processing, or null to calculate the batch size automatically.</param>
	public static void For(int fromInclusive, int toExclusive, FastParallelAction body, object? data = null, bool copyStackData = false, int? batchSize = null, [CallerMemberName] string? profilerName = null)
	{
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		if (toExclusive < fromInclusive)
		{
			throw new ArgumentOutOfRangeException("toExclusive", "toExclusive must be at least as large as fromInclusive");
		}
		if (!IsRunning)
		{
			throw new InvalidOperationException("FastParallel is not running.");
		}
		if (toExclusive <= fromInclusive)
		{
			return;
		}
		int total = toExclusive - fromInclusive;
		int realBatchSize = ((ThreadCount <= 0) ? total : (batchSize ?? Mathx.Max(total / (ThreadCount * 8), 1)));
		int batchCount = (total + realBatchSize - 1) / realBatchSize;
		ThreadCrumb crumb = GetCrumb();
		CrumbSnapshot prevCrumb = crumb.Save();
		if (batchCount == 1)
		{
			crumb.Set(CrumbState.RunningSingleBatch, null, profilerName, 0);
			body(fromInclusive, toExclusive, data);
			crumb.Restore(in prevCrumb);
			return;
		}
		TimeSpan startTime;
		if (EnableProfiling)
		{
			startTime = s_profilerSW.Elapsed;
		}
		else
		{
			Unsafe.SkipInit<TimeSpan>(out startTime);
		}
		ParallelTask task = ObjectPool<ParallelTask>.Alloc();
		task.CurBatch = 1;
		task.BatchCount = batchCount;
		task.PendingBatches = task.BatchCount;
		task.BatchSize = realBatchSize;
		task.FromInclusive = fromInclusive;
		task.ToExclusive = toExclusive;
		task.Body = body;
		task.Data = data;
		task.Name = profilerName;
		if (copyStackData)
		{
			task.StackData = DataStack.GetStackData();
		}
		task.SyncContext = SynchronizationContext.Current;
		task.RetainCount = 2;
		crumb.Set(CrumbState.AddingToLive, task, profilerName, 0);
		AddToLive(task, crumb);
		TimeSpan overhead1End;
		if (EnableProfiling)
		{
			overhead1End = s_profilerSW.Elapsed;
		}
		else
		{
			Unsafe.SkipInit<TimeSpan>(out overhead1End);
		}
		RunParallelBatch(task, 0, s_profilerThreadJobs[0], crumb);
		RunParallelTask(task, s_profilerThreadJobs[0], crumb);
		crumb.Set(CrumbState.WaitingUntilFinished, task, profilerName, -1);
		_WaitUntilFinished();
		TimeSpan overhead2Start;
		if (EnableProfiling)
		{
			overhead2Start = s_profilerSW.Elapsed;
		}
		else
		{
			Unsafe.SkipInit<TimeSpan>(out overhead2Start);
		}
		if (task.UnhandledExceptions.Count > 0)
		{
			lock (task.UnhandledExceptions)
			{
				throw new AggregateException("A FastParallel task threw one or more exceptions.", task.UnhandledExceptions);
			}
		}
		Release(task);
		crumb.Restore(in prevCrumb);
		if (!EnableProfiling)
		{
			return;
		}
		TimeSpan endTime = s_profilerSW.Elapsed;
		ProfilerTask pt = new ProfilerTask(profilerName, total, realBatchSize, startTime, endTime, overhead1End, overhead2Start);
		lock (s_profilerTasks)
		{
			s_profilerTasks.Add(pt);
		}
		[MethodImpl(MethodImplOptions.NoInlining)]
		void _WaitUntilFinished()
		{
			SpinWait sw = default;
			SpinWatchdog timeout = default;
			while (task.PendingBatches > 0)
			{
				sw.SpinOnce(-1);
				timeout.OnSpin("waiting for all of a task's batches to finish");
			}
		}
	}

	/// <summary>
	/// Outputs the results of the most recent profiling frame.
	/// </summary>
	public static void GetProfilerResults(out TimeSpan totalTime, out IReadOnlyList<ProfilerTask> tasks, out int threadCount)
	{
		totalTime = s_profilerSW.Elapsed;
		tasks = s_profilerTasks;
		threadCount = ThreadCount + 1;
	}

	/// <summary>
	/// Returns the profiled jobs for the most recent profiling frame of the specified thread.
	/// </summary>
	public static void GetProfilerThreadInfo(int threadIndex, out ProfilerThreadInterval wakeTime, out IReadOnlyList<ProfilerThreadInterval> jobs)
	{
		wakeTime = s_profilerThreadWakeTimes[threadIndex];
		jobs = s_profilerThreadJobs[threadIndex];
	}

	/// <summary>
	/// Returns a description of what every thread that has ever used FastParallel is currently doing. Intended for diagnosing freezes.
	/// This can be called from any thread at any time without blocking, but the result is only a best-effort snapshot
	/// because the other threads are not paused while it is being taken.
	/// </summary>
	public static string GetDebugState()
	{
		FixedSizePool<ParallelTask> liveTasks = s_liveTasks;
		long now = Environment.TickCount64;
		StringBuilder sb = new StringBuilder();
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(57, 4, stringBuilder);
		handler.AppendLiteral("FastParallel state: IsRunning=");
		handler.AppendFormatted(IsRunning);
		handler.AppendLiteral(", ThreadCount=");
		handler.AppendFormatted(ThreadCount);
		handler.AppendLiteral(", LiveTasks=");
		handler.AppendFormatted(liveTasks.Count);
		handler.AppendLiteral("/");
		handler.AppendFormatted(liveTasks.Capacity);
		stringBuilder2.AppendLine(ref handler);
		ThreadCrumb[] array = s_allCrumbs;
		foreach (ThreadCrumb crumb in array)
		{
			ParallelTask task = crumb.Task;
			long elapsed = Mathx.Max(now - crumb.StateStartTime, 0L);
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(22, 4, stringBuilder);
			handler.AppendLiteral("  Thread ");
			handler.AppendFormatted(crumb.ManagedThreadId);
			handler.AppendLiteral(" '");
			handler.AppendFormatted(crumb.ThreadName ?? "(unnamed)");
			handler.AppendLiteral("': ");
			handler.AppendFormatted(crumb.State);
			handler.AppendLiteral(" for ");
			handler.AppendFormatted(elapsed, "n0");
			handler.AppendLiteral(" ms");
			stringBuilder3.Append(ref handler);
			if (crumb.TaskName != null)
			{
				stringBuilder = sb;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder);
				handler.AppendLiteral(", task '");
				handler.AppendFormatted(crumb.TaskName);
				handler.AppendLiteral("', batch ");
				handler.AppendFormatted(crumb.Batch);
				stringBuilder4.Append(ref handler);
			}
			if (task != null)
			{
				stringBuilder = sb;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(70, 5, stringBuilder);
				handler.AppendLiteral(" (Task.Name='");
				handler.AppendFormatted(task.Name);
				handler.AppendLiteral("', CurBatch=");
				handler.AppendFormatted(task.CurBatch);
				handler.AppendLiteral(", BatchCount=");
				handler.AppendFormatted(task.BatchCount);
				handler.AppendLiteral(", PendingBatches=");
				handler.AppendFormatted(task.PendingBatches);
				handler.AppendLiteral(", RetainCount=");
				handler.AppendFormatted(task.RetainCount);
				handler.AppendLiteral(")");
				stringBuilder5.Append(ref handler);
			}
			sb.AppendLine();
		}
		return sb.ToString();
	}

	/// <summary>
	/// A single one of the parallel threads.
	/// </summary>
	private static void RunThread(List<ProfilerThreadInterval> profilerJobs, ref ProfilerThreadInterval wakeTime)
	{
		if (EnableProfiling)
		{
			wakeTime.Start = s_profilerSW.Elapsed;
		}
		ThreadCrumb crumb = GetCrumb();
		SpinWait sw = default;
		while (true)
		{
			if (!RunUntilEmpty(profilerJobs, crumb))
			{
				if (!IsRunning)
				{
					if (EnableProfiling)
					{
						wakeTime.End = s_profilerSW.Elapsed;
					}
					crumb.Set(CrumbState.WorkerSleeping, null, null, -1);
					s_wait.WaitOne();
					crumb.Set(CrumbState.WorkerSpinning, null, null, -1);
					if (EnableProfiling)
					{
						wakeTime.Start = s_profilerSW.Elapsed;
					}
					sw.Reset();
				}
				else
				{
					if (crumb.State != CrumbState.WorkerSpinning)
					{
						crumb.Set(CrumbState.WorkerSpinning, null, null, -1);
					}
					sw.SpinOnce(-1);
				}
			}
			else
			{
				sw.Reset();
			}
		}
	}

	/// <summary>
	/// Executes tasks from the queue until it is empty.
	/// </summary>
	/// <returns>Whether any tasks were executed.</returns>
	private static bool RunUntilEmpty(List<ProfilerThreadInterval> profilerJobs, ThreadCrumb crumb)
	{
		bool ret = false;
		SpinWait exhaustedSpin = default;
		ParallelTask task;
		while (TryPeek(out task, crumb))
		{
			SynchronizationContext.SetSynchronizationContext(task.SyncContext);
			DataStack.PushStackData(task.StackData);
			bool ranAny = RunParallelTask(task, profilerJobs, crumb);
			DataStack.PopStackData(task.StackData);
			SynchronizationContext.SetSynchronizationContext(null);
			Release(task);
			if (ranAny)
			{
				ret = true;
				exhaustedSpin.Reset();
				continue;
			}
			if (crumb.State != CrumbState.WaitingForRemoval)
			{
				crumb.Set(CrumbState.WaitingForRemoval, task, task.Name, -1);
			}
			exhaustedSpin.SpinOnce(-1);
		}
		return ret;
	}

	/// <summary>
	/// Executes the specified task in parallel until there is nothing more to execute.
	/// </summary>
	/// <returns>Whether this thread claimed any of the task's batches.</returns>
	private static bool RunParallelTask(ParallelTask task, List<ProfilerThreadInterval> profilerJobs, ThreadCrumb crumb)
	{
		if (task.CurBatch > task.BatchCount)
		{
			return false;
		}
		bool ranAny = false;
		int batch;
		while ((batch = Interlocked.Increment(ref task.CurBatch) - 1) < task.BatchCount)
		{
			ranAny = true;
			if (batch == task.BatchCount - 1)
			{
				crumb.Set(CrumbState.RemovingFromLive, task, task.Name, batch);
				RemoveFromLive(task, crumb);
			}
			RunParallelBatch(task, batch, profilerJobs, crumb);
		}
		return ranAny;
	}

	/// <summary>
	/// Executes a single batch from the specified task.
	/// </summary>
	private static void RunParallelBatch(ParallelTask task, int batch, List<ProfilerThreadInterval> profilerJobs, ThreadCrumb crumb)
	{
		int startIndex = task.FromInclusive + batch * task.BatchSize;
		int endIndex = Mathx.Min(startIndex + task.BatchSize, task.ToExclusive);
		crumb.Set(CrumbState.RunningBatch, task, task.Name, batch);
		TimeSpan start;
		if (EnableProfiling)
		{
			start = s_profilerSW.Elapsed;
		}
		else
		{
			Unsafe.SkipInit<TimeSpan>(out start);
		}
		try
		{
			task.Body(startIndex, endIndex, task.Data);
		}
		catch (Exception item)
		{
			lock (task.UnhandledExceptions)
			{
				task.UnhandledExceptions.Add(item);
			}
		}
		if (EnableProfiling)
		{
			TimeSpan end = s_profilerSW.Elapsed;
			profilerJobs.Add(new ProfilerThreadInterval(start, end));
		}
		Interlocked.Decrement(ref task.PendingBatches);
		crumb.Set(CrumbState.FinishedBatch, task, task.Name, batch);
	}

	/// <summary>
	/// Attempts to peek the next task from the queue.
	/// If successful, the retain count of the outputted task will be incremented and should be released by the caller.
	/// </summary>
	private static bool TryPeek([MaybeNullWhen(false)] out ParallelTask task, ThreadCrumb crumb)
	{
		SpinWatchdog timeout = default;
		SpinWait sw = default;
		while (s_liveTasks.TryPeek(out task))
		{
			while (true)
			{
				int curRetainCount = task.RetainCount;
				if (curRetainCount == 0)
				{
					break;
				}
				if (Interlocked.CompareExchange(ref task.RetainCount, curRetainCount + 1, curRetainCount) == curRetainCount)
				{
					return true;
				}
			}
			if (crumb.State != CrumbState.RetryingPeek)
			{
				crumb.Set(CrumbState.RetryingPeek, task, task.Name, -1);
			}
			timeout.OnSpin("retrying to peek a task that wasn't already recycled");
			sw.SpinOnce(-1);
		}
		return false;
	}

	/// <summary>
	/// Adds the specified task to the live task pool.
	/// </summary>
	private static void AddToLive(ParallelTask task, ThreadCrumb crumb)
	{
		s_resizeLock.EnterReadLock();
		bool success = s_liveTasks.TryPut(task);
		s_resizeLock.ExitReadLock();
		if (!success)
		{
			crumb.Set(CrumbState.ResizingLive, task, task.Name, -1);
			s_resizeLock.EnterWriteLock();
			if (!s_liveTasks.TryPut(task))
			{
				FixedSizePool<ParallelTask> newPool = new FixedSizePool<ParallelTask>(s_liveTasks);
				success = newPool.TryPut(task);
				s_liveTasks = newPool;
			}
			s_resizeLock.ExitWriteLock();
		}
	}

	/// <summary>
	/// Removes the specified task from the live task pool.
	/// </summary>
	private static void RemoveFromLive(ParallelTask task, ThreadCrumb crumb)
	{
		TempList<ParallelTask> putBack = null;
		SpinWatchdog timeout = default;
		ParallelTask taken;
		while ((taken = _Take(task, putBack, crumb, ref timeout)) != task)
		{
			if (putBack == null)
			{
				putBack = TempList<ParallelTask>.Alloc();
			}
			putBack.Add(taken);
			timeout.OnSpin("removing a task from the live pool");
		}
		if (putBack != null)
		{
			_PutBack(task, putBack, crumb);
			putBack.Dispose();
		}
		Release(task);
		static void _PutBack(ParallelTask parallelTask, List<ParallelTask> list, ThreadCrumb threadCrumb)
		{
			int batch = threadCrumb.Batch;
			threadCrumb.Set(CrumbState.PuttingBackLive, parallelTask, parallelTask.Name, batch);
			for (int i = 0; i < list.Count; i++)
			{
				AddToLive(list[i], threadCrumb);
			}
			threadCrumb.Set(CrumbState.RemovingFromLive, parallelTask, parallelTask.Name, batch);
		}
		static ParallelTask _Take(ParallelTask task2, List<ParallelTask>? list, ThreadCrumb crumb2, ref SpinWatchdog reference)
		{
			SpinWait sw = default;
			ParallelTask taken2;
			while (!s_liveTasks.TryTake(out taken2))
			{
				if (list != null && list.Count > 0)
				{
					_PutBack(task2, list, crumb2);
					list.Clear();
				}
				reference.OnSpin("removing a task from the live pool");
				sw.SpinOnce(-1);
			}
			return taken2;
		}
	}

	/// <summary>
	/// Releases a retention on the specified ParallelTask. If the retention count becomes zero, the task will be returned to the pool.
	/// </summary>
	private static void Release(ParallelTask task)
	{
		if (Interlocked.Decrement(ref task.RetainCount) == 0)
		{
			task.Body = null;
			task.Data = null;
			task.StackData.Dispose();
			task.SyncContext = null;
			task.UnhandledExceptions.Clear();
			ObjectPool<ParallelTask>.Recycle(task);
		}
	}

	/// <summary>
	/// Returns the crumb for the current thread, creating and registering it if it doesn't exist yet.
	/// </summary>
	private static ThreadCrumb GetCrumb()
	{
		return s_crumb ?? _Create();
		static ThreadCrumb _Create()
		{
			ThreadCrumb crumb = new ThreadCrumb(Thread.CurrentThread);
			using (s_allCrumbsLock.EnterScope())
			{
				ThreadCrumb[] array = s_allCrumbs;
				int num = 0;
				ThreadCrumb[] array2 = new ThreadCrumb[1 + array.Length];
				ReadOnlySpan<ThreadCrumb> readOnlySpan = new ReadOnlySpan<ThreadCrumb>(array);
				readOnlySpan.CopyTo(new Span<ThreadCrumb>(array2).Slice(num, readOnlySpan.Length));
				num += readOnlySpan.Length;
				array2[num] = crumb;
				s_allCrumbs = array2;
			}
			s_crumb = crumb;
			return crumb;
		}
	}
}
