using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Pooling;
using Halfling.Serialization.Base;

namespace Halfling.Serialization;

/// <summary>
/// Stores the current state of an ObjectText serialization or deserialization operation.
/// </summary>
public class SerialState : IDisposable
{
	[ThreadStatic]
	private static SerialState? s_cur;

	private readonly int _initBeginCount;

	private int _beginCount;

	private SerialState? _restoreState;

	private readonly Dictionary<object, List<(ITrackingContext? Context, object Obj)>> _trackedObjects;

	private readonly Dictionary<object, object> _trackedSources;

	private readonly Dictionary<int, TempDictionary<object, object?>> _customObjects;

	/// <summary>
	/// Gets the current in-progress operation for the current thread, or null if there is no operation in progress.
	/// </summary>
	public static SerialState? CurrentOperation => s_cur;

	/// <summary>
	/// Private constructor to enforce BeginOperation()/EndOperation() calls.
	/// </summary>
	public SerialState()
	{
		_initBeginCount = 1;
		_beginCount = 1;
		_trackedObjects = new Dictionary<object, List<(ITrackingContext, object)>>();
		_trackedSources = new Dictionary<object, object>();
		_customObjects = new Dictionary<int, TempDictionary<object, object>>();
	}

	/// <summary>
	/// Creates a new SerialState from the specified parent SerialState.
	/// </summary>
	public SerialState(SerialState parentState)
	{
		_beginCount = parentState._beginCount + 1;
		_initBeginCount = _beginCount;
		_trackedObjects = parentState._trackedObjects;
		_trackedSources = parentState._trackedSources;
		_customObjects = new Dictionary<int, TempDictionary<object, object>>(parentState._customObjects);
	}

	/// <summary>
	/// Should be called to begin an operation or sub-operation and retrieve the current serialization state.
	/// </summary>
	/// <param name="parentThreadSerialState">If not null, theSerialState of the serialization operation's parent thread. </param>
	/// <returns>The current serialization state. The returned object can be used within a 'using' statement to automatically call EndOperation() at the end of the block.</returns>
	public static SerialState BeginOperation(SerialState? parentThreadSerialState = null)
	{
		SerialState cur = s_cur;
		if (parentThreadSerialState != null)
		{
			SerialState restoreState = cur;
			cur = (s_cur = new SerialState(parentThreadSerialState));
			cur._restoreState = restoreState;
		}
		else if (cur == null)
		{
			cur = (s_cur = new SerialState());
		}
		else
		{
			cur._beginCount++;
		}
		return cur;
	}

	/// <summary>
	/// Should be called to end an operation or sub-operation. Once a matching EndOperation() call has been made for every BeginOperation() call,
	/// the current serialization state will be destroyed.
	/// </summary>
	public static void EndOperation()
	{
		SerialState cur = s_cur ?? throw new InvalidOperationException("Cannot call EndOperation() before calling BeginOperation().");
		if (cur._beginCount < cur._initBeginCount)
		{
			throw new InvalidOperationException("EndOperation() called too many time.");
		}
		if (cur._customObjects.Remove(cur._beginCount, out TempDictionary<object, object> customObjects))
		{
			customObjects.Dispose();
		}
		cur._beginCount--;
		if (cur._beginCount < cur._initBeginCount)
		{
			s_cur = cur._restoreState;
		}
	}

	/// <summary>
	/// Associates the specified object with the specified source so that the object can be retrieved later.
	/// </summary>
	/// <param name="trackingContext">Used to disambiguate multiple tracked objects with the same source but different contexts.</param>
	public void TrackObject(object source, object obj, ITrackingContext? trackingContext)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		lock (_trackedObjects)
		{
			if (!_trackedObjects.TryGetValue(source, out List<(ITrackingContext, object)> objs))
			{
				_trackedObjects.Add(source, objs = new List<(ITrackingContext, object)>());
			}
			objs.Add((trackingContext, obj));
		}
	}

	/// <summary>
	/// Returns the previously-tracked object associated with the specified source and compatible with the specified type.
	/// The first-tracked object associated with the specified source that is compatible with the specified type will be returned.
	/// </summary>
	/// <param name="currentContext">Used to disambiguate multiple tracked objects with the same source but different contexts.</param>
	public object GetTrackedObject(object source, Type ofType, object? currentContext)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (ofType == null)
		{
			throw new ArgumentNullException("ofType");
		}
		if (TryGetTrackedObject(source, ofType, out object obj, currentContext))
		{
			return obj;
		}
		throw new KeyNotFoundException("No tracked object found matching specified source, type, and context.");
	}

	/// <summary>
	/// Attempts to retrieve a previously-tracked object associated with the specified source and compatible with the specified type.
	/// The first-tracked object associated with the specified source that is compatible with the specified type will be retrieved.
	/// </summary>
	/// <param name="obj">The type-compatible object that was associated with the source, or null if there was nothing associated with that source or none of the associated objects were compatible with the specified type.</param>
	/// <returns>True if there was a type-compatible object (or null value) associated with the source; otherwise false.</returns>
	public bool TryGetTrackedObject(object source, Type ofType, [MaybeNullWhen(false)] out object obj, object? currentContext)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (ofType == null)
		{
			throw new ArgumentNullException("ofType");
		}
		lock (_trackedObjects)
		{
			if (_trackedObjects.TryGetValue(source, out List<(ITrackingContext, object)> objs))
			{
				foreach (var (tc, o) in objs)
				{
					if (ofType.IsInstanceOfType(o) && (tc == null || tc.MatchesContext(currentContext)))
					{
						obj = o;
						return true;
					}
				}
			}
		}
		obj = null;
		return false;
	}

	/// <summary>
	/// Associates the specified source with the specified object so that the source can be retrieved later.
	/// </summary>
	public void TrackSource(object obj, object source)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		lock (_trackedSources)
		{
			_trackedSources.Add(obj, source);
		}
	}

	/// <summary>
	/// Returns the previously-tracked source associated with the specified object.
	/// </summary>
	public object GetTrackedSource(object obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		lock (_trackedSources)
		{
			return _trackedSources[obj];
		}
	}

	/// <summary>
	/// Attempts to retrieve the previously-tracked source associated with the specified object.
	/// </summary>
	/// <param name="node">The source that was associated with the object, or null if there was no source associated with the object.</param>
	/// <returns>True if there was an associated source; otherwise false.</returns>
	public bool TryGetTrackedSource(object obj, [MaybeNullWhen(false)] out object node)
	{
		lock (_trackedSources)
		{
			return _trackedSources.TryGetValue(obj, out node);
		}
	}

	/// <summary>
	/// Associates an object with a key that can be retrieved by the current operation and any sub-operations.
	/// Once the current operation is ended, the object will no longer be available. If the specified key is
	/// already defined in any parent operations, then the new value will override the parent value until
	/// the current operation has ended.
	/// </summary>
	public void SetCustomObject(object key, object? value)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (!_customObjects.TryGetValue(_beginCount, out TempDictionary<object, object> customObjects))
		{
			_customObjects.Add(_beginCount, customObjects = TempDictionary<object, object>.Alloc());
		}
		customObjects[key] = value;
	}

	/// <summary>
	/// Associates an object with a type that can be retrieved by the current operation and any sub-operations.
	/// Once the current operation is ended, the object will no longer be available. If the specified type is
	/// already defined in any parent operations, then the new value will override the parent value until
	/// the current operation has ended.
	/// </summary>
	public void SetCustomObject<T>(T? value)
	{
		SetCustomObject(typeof(T), value);
	}

	/// <summary>
	/// Returns the object associated with the specified key that has beed defined for the current
	/// operation or any parent operation.
	/// </summary>
	public object? GetCustomObject(object key)
	{
		if (TryGetCustomObject(key, out object ret))
		{
			return ret;
		}
		throw new KeyNotFoundException();
	}

	/// <summary>
	/// Returns the object associated with the specified type that has been defined for the current
	/// operation or any parent operation.
	/// </summary>
	public T GetCustomObject<T>()
	{
		if (TryGetCustomObject(typeof(T), out object ret))
		{
			return (T)ret;
		}
		throw new KeyNotFoundException();
	}

	/// <summary>
	/// Attempts to retrieve the object associated with the specified key that has been defined for the current
	/// operation or any parent operation.
	/// </summary>
	/// <param name="value">The found object, or null if no object was associated with the specified key.</param>
	/// <returns>True if an object was found; otherwise false.</returns>
	public bool TryGetCustomObject(object key, out object? value)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		for (int i = _beginCount; i >= 1; i--)
		{
			if (_customObjects.TryGetValue(i, out TempDictionary<object, object> customObjects) && customObjects.TryGetValue(key, out value))
			{
				return true;
			}
		}
		value = null;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the object associated with the specified type that has been defined for the current
	/// operation or any parent operation.
	/// </summary>
	/// <param name="value">The found object, or null if no object was associated with the specified type.</param>
	/// <returns>True if an object was found; otherwise false.</returns>
	public bool TryGetCustomObject<T>([MaybeNullWhen(false)] out T value)
	{
		if (TryGetCustomObject(typeof(T), out object ret))
		{
			value = (T)ret;
			return true;
		}
		value = default;
		return false;
	}

	/// <summary>
	/// Called SerialState.EndOperation().
	/// </summary>
	void IDisposable.Dispose()
	{
		EndOperation();
	}
}
