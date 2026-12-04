using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Pooling;

namespace Halfling.Events;

/// <summary>
/// An event handler that weakly-references its target object and automatically unregisters
/// itself once its target has been garbage-collected.
/// </summary>
public static class WeakEventHandler
{
	/// <summary>
	/// Stores the state for a particular event on a particular source object.
	/// </summary>
	private class EventState<TEventArgs>
	{
		private readonly object? _source;

		private readonly EventInfo _eventInfo;

		private readonly EventHandler<TEventArgs> _handler;

		private readonly List<Subscriber<TEventArgs>> _subscribers = new List<Subscriber<TEventArgs>>();

		private int _countAfterLastPurge;

		private bool _registered;

		public EventState(object? source, EventInfo eventInfo)
		{
			_source = source;
			_eventInfo = eventInfo;
			_handler = OnSourceEventFired;
		}

		/// <summary>
		/// Adds the specified Subscriber to the list that will be invoked when the source event fires.
		/// </summary>
		public void AddSubscriber(Subscriber<TEventArgs> eventHandler)
		{
			lock (_subscribers)
			{
				if (_subscribers.Count == _subscribers.Capacity || _subscribers.Count + 1 > _countAfterLastPurge * 2)
				{
					Purge();
				}
				_subscribers.Add(eventHandler);
				if (!_registered)
				{
					_eventInfo.AddMethod.Invoke(_source, new object[1] { _handler });
					_registered = true;
				}
			}
		}

		/// <summary>
		/// Removes the Subscriber that matches the specified event handler.
		/// </summary>
		public bool RemoveSubscriber(EventHandler<TEventArgs> eventHandler)
		{
			bool ret = false;
			lock (_subscribers)
			{
				int i = 0;
				while (i < _subscribers.Count)
				{
					Subscriber<TEventArgs> s = _subscribers[i];
					if (s.Target.TryGetTarget(out object target))
					{
						if (target == eventHandler.Target && eventHandler.Method == s.Method)
						{
							_subscribers.RemoveAt(i);
							_countAfterLastPurge--;
							ret = true;
							break;
						}
						i++;
					}
					else
					{
						_subscribers.RemoveAt(i);
						_countAfterLastPurge--;
					}
				}
				if (_subscribers.Count == 0 && _registered)
				{
					_eventInfo.RemoveMethod.Invoke(_source, new object[1] { _handler });
					_registered = false;
				}
			}
			return ret;
		}

		/// <summary>
		/// Called when the source event has fired.
		/// </summary>
		private void OnSourceEventFired(object? sender, TEventArgs args)
		{
			using TempList<Subscriber<TEventArgs>> toCall = TempList<Subscriber<TEventArgs>>.Alloc();
			lock (_subscribers)
			{
				toCall.AddRange(_subscribers);
			}
			bool hasDead = false;
			for (int i = 0; i < toCall.Count; i++)
			{
				Subscriber<TEventArgs> s = toCall[i];
				if (s.Target.TryGetTarget(out object target))
				{
					s.OpenEventHandler.Invoke(target, sender, args);
				}
				else
				{
					hasDead = true;
				}
			}
			if (!hasDead)
			{
				return;
			}
			lock (_subscribers)
			{
				Purge();
				if (_subscribers.Count == 0 && _registered)
				{
					_eventInfo.RemoveMethod.Invoke(_source, new object[1] { _handler });
					_registered = false;
				}
			}
		}

		/// <summary>
		/// Purges all dead subscribers.
		/// Need to lock on _subscribers.
		/// </summary>
		private void Purge()
		{
			int i = 0;
			while (i < _subscribers.Count)
			{
				Subscriber<TEventArgs> s = _subscribers[i];
				if (s.Target.TryGetTarget(out object _))
				{
					i++;
				}
				else
				{
					_subscribers.RemoveAt(i);
				}
			}
			_countAfterLastPurge = _subscribers.Count;
		}
	}

	/// <summary>
	/// Stores a weak reference to a particular subscriber's event handler.
	/// </summary>
	private class Subscriber<TEventArgs>
	{
		private static readonly ConcurrentDictionary<MethodInfo, IOpenDelegate<TEventArgs>> s_openDelegates = new ConcurrentDictionary<MethodInfo, IOpenDelegate<TEventArgs>>();

		public readonly IOpenDelegate<TEventArgs> OpenEventHandler;

		public readonly WeakReference<object> Target;

		public readonly MethodInfo Method;

		public Subscriber(EventHandler<TEventArgs> eventHandler)
		{
			if (eventHandler.Target == null)
			{
				throw new ArgumentException("Only instance methods are supported.", "eventHandler");
			}
			Method = eventHandler.Method;
			OpenEventHandler = s_openDelegates.GetOrAdd(Method, (MethodInfo mi) =>
			{
				if (mi.IsStatic)
				{
					throw new ArgumentException("Only instance methods are supported.", "eventHandler");
				}
				if (mi.DeclaringType.IsValueType)
				{
					throw new ArgumentException("Value types are not supported.", "eventHandler");
				}
				Type type = typeof(OpenDelegate<, >).MakeGenericType(mi.DeclaringType, typeof(TEventArgs));
				ConstructorInfo constructor = type.GetConstructor(new Type[1] { typeof(MethodInfo) });
				return (IOpenDelegate<TEventArgs>)constructor.Invoke(new object[1] { mi });
			});
			Target = new WeakReference<object>(eventHandler.Target);
		}
	}

	/// <summary>
	/// Exposes an Invoke() method.
	/// </summary>
	private interface IOpenDelegate<in TEventArgs>
	{
		void Invoke(object target, object? sender, TEventArgs e);
	}

	/// <summary>
	/// Wraps a delegate to a particular method without binding the actual target object.
	/// </summary>
	private class OpenDelegate<TTarget, TEventArgs> : IOpenDelegate<TEventArgs> where TTarget : class
	{
		private delegate void OpenEventHandler(TTarget target, object? sender, TEventArgs e);

		private readonly OpenEventHandler _openInvoker;

		public OpenDelegate(MethodInfo method)
		{
			_openInvoker = (OpenEventHandler)Delegate.CreateDelegate(typeof(OpenEventHandler), null, method);
		}

		public void Invoke(object target, object? sender, TEventArgs e)
		{
			_openInvoker(Unsafe.As<TTarget>(target), sender, e);
		}
	}

	/// <summary>
	/// Caches EventInfo objects so that they can be retrieved without using reflection every time.
	/// </summary>
	private static class EventInfoCache<TSource>
	{
		private static readonly Dictionary<(string EventName, bool AllowNonPublic), EventInfo> s_cache = new Dictionary<(string, bool), EventInfo>();

		public static EventInfo Get(string eventName, bool allowNonPublic)
		{
			lock (s_cache)
			{
				(string, bool) key = (eventName, allowNonPublic);
				if (!s_cache.TryGetValue(key, out EventInfo eventInfo))
				{
					BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy;
					if (allowNonPublic)
					{
						flags |= BindingFlags.NonPublic;
					}
					eventInfo = typeof(TSource).GetEvent(eventName, flags);
					if (eventInfo == null)
					{
						throw new InvalidOperationException($"Object of type {typeof(TSource)} does not have non-static event '{eventName}'.");
					}
					s_cache.Add(key, eventInfo);
				}
				return eventInfo;
			}
		}
	}

	private static readonly ConditionalWeakTable<object, Dictionary<EventInfo, object>> s_sourceObjects = new ConditionalWeakTable<object, Dictionary<EventInfo, object>>();

	private static readonly Dictionary<EventInfo, object> s_staticEvents = new Dictionary<EventInfo, object>();

	private static readonly Dictionary<(Type Type, string EventName, bool AllowNonPublic), EventInfo> s_staticEventInfoCache = new Dictionary<(Type, string, bool), EventInfo>();

	/// <summary>
	/// Subscribes the specified event handler to an event on the specified source.
	/// This allows the target of the event and its EventHandler delegate to be garbage-collected.
	/// </summary>
	/// <param name="source">The object providing the event to be subscribed to.</param>
	/// <param name="eventName">The name of the event to be subscribed to.</param>
	/// <param name="eventHandler">The EventHandler that will be invoked when the source's event is fired.</param>
	/// <param name="allowNonPublic">If true, this method will work for non-public events.</param>
	public static void Subscribe<TSource, TEventArgs>(TSource source, string eventName, EventHandler<TEventArgs> eventHandler, bool allowNonPublic = false) where TSource : class
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (eventName == null)
		{
			throw new ArgumentNullException("eventName");
		}
		if (eventHandler == null)
		{
			throw new ArgumentNullException("eventHandler");
		}
		EventInfo eventInfo = EventInfoCache<TSource>.Get(eventName, allowNonPublic);
		if (eventInfo.EventHandlerType != typeof(EventHandler<TEventArgs>))
		{
			throw new InvalidOperationException($"Expected to subscribe to event '{eventName}' of type {typeof(EventHandler<TEventArgs>)} but found event of type {eventInfo.EventHandlerType}.");
		}
		Subscriber<TEventArgs> subscriber = new Subscriber<TEventArgs>(eventHandler);
		Dictionary<EventInfo, object> events = s_sourceObjects.GetValue(source, (object _) => new Dictionary<EventInfo, object>());
		SubscribeHelper(source, events, eventInfo, subscriber);
	}

	/// <summary>
	/// Subscribes the specified event handler to a static event on the specified source type.
	/// This allows the target of the event and its EventHandler delegate to be garbage-collected.
	/// </summary>
	/// <param name="sourceType">The type containing the static event to subscribe to.</param>
	/// <param name="eventName">The name of the event to be subscribed to.</param>
	/// <param name="eventHandler">The EventHandler that will be invoked when the source type's event is fired.</param>
	/// <param name="allowNonPublic">If true, this method will work for non-public events.</param>
	public static void SubscribeStatic<TEventArgs>(Type sourceType, string eventName, EventHandler<TEventArgs> eventHandler, bool allowNonPublic = false)
	{
		if (sourceType == null)
		{
			throw new ArgumentNullException("sourceType");
		}
		if (eventName == null)
		{
			throw new ArgumentNullException("eventName");
		}
		if (eventHandler == null)
		{
			throw new ArgumentNullException("eventHandler");
		}
		EventInfo eventInfo = GetStaticEventInfo(sourceType, eventName, allowNonPublic);
		if (eventInfo.EventHandlerType != typeof(EventHandler<TEventArgs>))
		{
			throw new InvalidOperationException($"Expected to subscribe to static event '{eventName}' of type {typeof(EventHandler<TEventArgs>)} but found event of type {eventInfo.EventHandlerType}.");
		}
		Subscriber<TEventArgs> subscriber = new Subscriber<TEventArgs>(eventHandler);
		SubscribeHelper<object, TEventArgs>(null, s_staticEvents, eventInfo, subscriber);
	}

	/// <summary>
	/// Unsubscribes the specified event handler from an event on the specified source.
	/// The event handler should previously have been subscribed using WeakEventHandler.Subscribe().
	/// </summary>
	/// <param name="source">The object providing the event to be unsubscribed from.</param>
	/// <param name="eventName">The name of the event to be unsubscribed from.</param>
	/// <param name="eventHandler">The EventHandler that should no longer be invoked when the source's event is fired.</param>
	/// <param name="allowNonPublic">If true, this method will work for non-public events.</param>
	public static void Unsubscribe<TSource, TEventArgs>(TSource source, string eventName, EventHandler<TEventArgs> eventHandler, bool allowNonPublic = false) where TSource : class
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (eventName == null)
		{
			throw new ArgumentNullException("eventName");
		}
		if (eventHandler == null)
		{
			throw new ArgumentNullException("eventHandler");
		}
		EventInfo eventInfo = EventInfoCache<TSource>.Get(eventName, allowNonPublic);
		if (eventInfo.EventHandlerType != typeof(EventHandler<TEventArgs>))
		{
			throw new InvalidOperationException($"Expected to unsubscribe from event '{eventName}' of type {typeof(EventHandler<TEventArgs>)} but found event of type {eventInfo.EventHandlerType}.");
		}
		if (s_sourceObjects.TryGetValue(source, out Dictionary<EventInfo, object> events) && UnsubscribeHelper(eventName, eventHandler, events, eventInfo))
		{
			return;
		}
		throw new InvalidOperationException($"The specified event handler was not subscribed to event {eventName} on object of type {typeof(TSource)}.");
	}

	/// <summary>
	/// Unsubscribes the specified event handler from a static event on the specified source.
	/// The event handler should previously have been subscribed using WeakEventHandler.SubscribeStatic().
	/// </summary>
	/// <param name="sourceType">The type containing the static event to unsubscribe from.</param>
	/// <param name="eventName">The name of the event to be unsubscribed from.</param>
	/// <param name="eventHandler">The EventHandler that should no longer be invoked when the source's event is fired.</param>
	/// <param name="allowNonPublic">If true, this method will work for non-public events.</param>
	public static void UnsubscribeStatic<TEventArgs>(Type sourceType, string eventName, EventHandler<TEventArgs> eventHandler, bool allowNonPublic = false)
	{
		if (sourceType == null)
		{
			throw new ArgumentNullException("sourceType");
		}
		if (eventName == null)
		{
			throw new ArgumentNullException("eventName");
		}
		if (eventHandler == null)
		{
			throw new ArgumentNullException("eventHandler");
		}
		EventInfo eventInfo = GetStaticEventInfo(sourceType, eventName, allowNonPublic);
		if (eventInfo.EventHandlerType != typeof(EventHandler<TEventArgs>))
		{
			throw new InvalidOperationException($"Expected to unsubscribe from static event '{eventName}' of type {typeof(EventHandler<TEventArgs>)} but found event of type {eventInfo.EventHandlerType}.");
		}
		if (UnsubscribeHelper(eventName, eventHandler, s_staticEvents, eventInfo))
		{
			return;
		}
		throw new InvalidOperationException($"The specified event handler was not subscribed to static event {eventName} on type {sourceType}.");
	}

	/// <summary>
	/// Finishes the subscription registration for the Subscribe() and SubscribeStatic() methods.
	/// </summary>
	private static void SubscribeHelper<TSource, TEventArgs>(TSource? source, Dictionary<EventInfo, object> events, EventInfo eventInfo, Subscriber<TEventArgs> subscriber)
	{
		EventState<TEventArgs> state = null;
		lock (events)
		{
			if (events.TryGetValue(eventInfo, out object stateObj))
			{
				state = (EventState<TEventArgs>)stateObj;
			}
			else
			{
				state = new EventState<TEventArgs>(source, eventInfo);
				events.Add(eventInfo, state);
			}
		}
		state.AddSubscriber(subscriber);
	}

	/// <summary>
	/// Finishes the subscription de-registration from the Unsubscribe() and UnsubscribeStatic() methods.
	/// </summary>
	private static bool UnsubscribeHelper<TEventArgs>(string eventName, EventHandler<TEventArgs> eventHandler, Dictionary<EventInfo, object> events, EventInfo eventInfo)
	{
		EventState<TEventArgs> state = null;
		lock (events)
		{
			if (!events.TryGetValue(eventInfo, out object stateObj))
			{
				return false;
			}
			state = stateObj as EventState<TEventArgs>;
			if (state == null)
			{
				throw new InvalidOperationException($"Expected to unsubscribe to event '{eventName}' of type {typeof(EventHandler<TEventArgs>)} but found event of a different type.");
			}
		}
		if (state.RemoveSubscriber(eventHandler))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the EventInfo for the specified source type and event name, loading it from a cache if possible.
	/// </summary>
	private static EventInfo GetStaticEventInfo(Type sourceType, string eventName, bool allowNonPublic)
	{
		lock (s_staticEventInfoCache)
		{
			(Type, string, bool) key = (sourceType, eventName, allowNonPublic);
			if (!s_staticEventInfoCache.TryGetValue(key, out EventInfo eventInfo))
			{
				BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy;
				if (allowNonPublic)
				{
					flags |= BindingFlags.NonPublic;
				}
				eventInfo = sourceType.GetEvent(eventName, flags);
				if (eventInfo == null)
				{
					throw new InvalidOperationException($"Type {sourceType} does not have static event '{eventName}'.");
				}
				s_staticEventInfoCache.Add(key, eventInfo);
			}
			return eventInfo;
		}
	}
}
