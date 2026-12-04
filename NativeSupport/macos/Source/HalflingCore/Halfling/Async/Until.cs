using System;
using System.Reflection;
using System.Threading.Tasks;

namespace Halfling.Async;

/// <summary>
/// Contains methods that return tasks that don't complete until a certain criteria is met.
/// </summary>
public static class Until
{
	/// <summary>
	/// A callback delegate used to subscribe or unsubscribe from an event.
	/// </summary>
	public delegate void EventSubscriber<TEventArgs>(EventHandler<TEventArgs> eventHandler) where TEventArgs : EventArgs;

	/// <summary>
	/// Returns a task that completes when an observed event is invoked.
	/// </summary>
	/// <param name="subscribe">A delegate that is called to subscribe an event handler to the observed event.</param>
	/// <param name="unsubscribe">A delegate that is called to unsubscribe an event handler from the observed event.</param>
	public static Task<TEventArgs> Event<TEventArgs>(EventSubscriber<TEventArgs> subscribe, EventSubscriber<TEventArgs> unsubscribe) where TEventArgs : EventArgs
	{
		if (subscribe == null)
		{
			throw new ArgumentNullException("subscribe");
		}
		if (unsubscribe == null)
		{
			throw new ArgumentNullException("unsubscribe");
		}
		TaskCompletionSource<TEventArgs> tcs = new TaskCompletionSource<TEventArgs>();
		subscribe(_Handler);
		return tcs.Task;
		void _Handler(object? obj, TEventArgs e)
		{
			unsubscribe(_Handler);
			tcs.SetResult(e);
		}
	}

	/// <summary>
	/// Returns a task that completes when an observed event is invoked.
	/// </summary>
	/// <param name="eventSource">The object that is the source of the event to be observed.</param>
	/// <param name="eventName">The name of the event to be reserved.</param>
	public static Task<TEventArgs> Event<TEventArgs>(object eventSource, string eventName) where TEventArgs : EventArgs
	{
		if (eventSource == null)
		{
			throw new ArgumentNullException("eventSource");
		}
		if (eventName == null)
		{
			throw new ArgumentNullException("eventName");
		}
		Type type = eventSource.GetType();
		EventInfo eventInfo = type.GetEvent(eventName, BindingFlags.Instance | BindingFlags.Public);
		if (eventInfo == null)
		{
			throw new InvalidOperationException($"Object '{eventSource}' does not contain a public instance event named '{eventName}'.");
		}
		return Event((EventHandler<TEventArgs> eh) =>
		{
			eventInfo.AddEventHandler(eventSource, eh);
		}, (EventHandler<TEventArgs> eh) =>
		{
			eventInfo.RemoveEventHandler(eventSource, eh);
		});
	}

	/// <summary>
	/// Returns a task that completes when an observed static event is invoked.
	/// </summary>
	/// <param name="staticEventSource">The type containing the static event.</param>
	/// <param name="staticEventName">The name of the static event.</param>
	public static Task<TEventArgs> Event<TEventArgs>(Type staticEventSource, string staticEventName) where TEventArgs : EventArgs
	{
		if (staticEventSource == null)
		{
			throw new ArgumentNullException("staticEventSource");
		}
		if (staticEventName == null)
		{
			throw new ArgumentNullException("staticEventName");
		}
		EventInfo eventInfo = staticEventSource.GetEvent(staticEventName, BindingFlags.Static | BindingFlags.Public);
		if (eventInfo == null)
		{
			throw new InvalidOperationException($"Type '{staticEventSource.FullName}' does not contain a public static event named '{staticEventName}'.");
		}
		return Event((EventHandler<TEventArgs> eh) =>
		{
			eventInfo.AddEventHandler(null, eh);
		}, (EventHandler<TEventArgs> eh) =>
		{
			eventInfo.RemoveEventHandler(null, eh);
		});
	}
}
