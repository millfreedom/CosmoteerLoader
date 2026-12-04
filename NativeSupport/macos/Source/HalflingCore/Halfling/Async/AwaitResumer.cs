using System.Collections.Generic;
using System.Threading.Tasks;
using Halfling.Pooling;

namespace Halfling.Async;

/// <summary>
/// An object containing an async UntilResumed() method that doesn't complete until the Resume() method is called.
/// </summary>
public class AwaitResumer<TResult>
{
	private readonly List<TaskCompletionSource<TResult>> _completionSources = new List<TaskCompletionSource<TResult>>();

	/// <summary>
	/// Returns a task that is not completed until the next call to Resume().
	/// </summary>
	public Task<TResult> UntilResumed()
	{
		TaskCompletionSource<TResult> completionSource = new TaskCompletionSource<TResult>();
		lock (_completionSources)
		{
			_completionSources.Add(completionSource);
		}
		return completionSource.Task;
	}

	/// <summary>
	/// Completes all Tasks returned by the UntilResumed() method.
	/// </summary>
	public void Resume(TResult result)
	{
		using TempList<TaskCompletionSource<TResult>> temp = TempList<TaskCompletionSource<TResult>>.Alloc();
		lock (_completionSources)
		{
			if (_completionSources.Count > 0)
			{
				temp.AddRange(_completionSources);
				_completionSources.Clear();
			}
		}
		foreach (TaskCompletionSource<TResult> completionSource in temp)
		{
			completionSource.SetResult(result);
		}
	}
}
/// <summary>
/// An object containing an async UntilResumed() method that doesn't complete until the Resume() method is called.
/// </summary>
public class AwaitResumer
{
	private readonly List<TaskCompletionSource<object?>> _completionSources = new List<TaskCompletionSource<object>>();

	/// <summary>
	/// Returns a task that is not completed until the next call to Resume().
	/// </summary>
	public Task UntilResumed()
	{
		TaskCompletionSource<object> completionSource = new TaskCompletionSource<object>();
		lock (_completionSources)
		{
			_completionSources.Add(completionSource);
		}
		return completionSource.Task;
	}

	/// <summary>
	/// Completes all Tasks returned by the UntilResumed() method.
	/// </summary>
	public void Resume()
	{
		using TempList<TaskCompletionSource<object>> temp = TempList<TaskCompletionSource<object>>.Alloc();
		lock (_completionSources)
		{
			if (_completionSources.Count > 0)
			{
				temp.AddRange(_completionSources);
				_completionSources.Clear();
			}
		}
		foreach (TaskCompletionSource<object> completionSource in temp)
		{
			completionSource.SetResult(null);
		}
	}
}
