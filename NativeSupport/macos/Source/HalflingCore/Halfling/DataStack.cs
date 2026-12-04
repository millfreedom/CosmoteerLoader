using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Collections;
using Halfling.Pooling;

namespace Halfling;

/// <summary>
/// Allows data to be pushed onto a thread-global stack so that it can be accessed
/// by called methods without having to pass that data as actual arguments.
/// </summary>
public static class DataStack
{
	/// <summary>
	/// Automatically calls DataStack.PopStackFrame() when disposed.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public readonly struct StackFramePopper : IDisposable
	{
		public void Dispose()
		{
			PopStackFrame();
		}
	}

	/// <summary>
	/// Contains all of the data necessary to restore a data stack.
	/// </summary>
	public struct StackData : IDisposable
	{
		public TempList<TempDictionary<object, object?>>? Stack { get; set; }

		/// <summary>
		/// Creates a StackData object that is a copy of the specified stack data collection. May be null.
		/// </summary>
		public StackData(List<TempDictionary<object, object?>>? stack)
		{
			if (stack != null && stack.Count > 0)
			{
				Stack = TempList<TempDictionary<object, object>>.Alloc();
				for (int i = 0; i < stack.Count; i++)
				{
					TempDictionary<object, object> dict = TempDictionary<object, object>.Alloc();
					foreach (KeyValuePair<object, object> kvp in stack[i])
					{
						dict.Add(kvp.Key, kvp.Value);
					}
					Stack.Add(dict);
				}
			}
			else
			{
				Stack = null;
			}
		}

		/// <summary>
		/// Releases the temporary collections back to their object pools.
		/// </summary>
		public void Dispose()
		{
			if (Stack != null)
			{
				for (int i = 0; i < Stack.Count; i++)
				{
					Stack[i].Dispose();
				}
				Stack.Dispose();
				Stack = null;
			}
		}
	}

	[ThreadStatic]
	private static List<TempDictionary<object, object?>>? s_stack;

	/// <summary>
	/// Pushes a new stack frame onto the data stack.
	/// At least one stack frame must be pushed before data can be set or retrieved.
	/// </summary>
	public static StackFramePopper PushStackFrame()
	{
		List<TempDictionary<object, object>> stack = s_stack ?? (s_stack = new List<TempDictionary<object, object>>());
		stack.Add(TempDictionary<object, object>.Alloc());
		return default;
	}

	/// <summary>
	/// Pushes a new stack frame onto the data stack and associates the specified value with the specified key.
	/// At least one stack frame must be pushed before data can be set or retrieved.
	/// </summary>
	public static StackFramePopper PushStackFrame(object key, object value)
	{
		List<TempDictionary<object, object>> stack = s_stack ?? (s_stack = new List<TempDictionary<object, object>>());
		stack.Add(TempDictionary<object, object>.Alloc());
		Set(key, value);
		return default;
	}

	/// <summary>
	/// Pushes a new stack frame onto the data stack and associates the specified value with the specified type key.
	/// At least one stack frame must be pushed before data can be set or retrieved.
	/// </summary>
	public static StackFramePopper PushStackFrame<T>(T value)
	{
		List<TempDictionary<object, object>> stack = s_stack ?? (s_stack = new List<TempDictionary<object, object>>());
		stack.Add(TempDictionary<object, object>.Alloc());
		Set(typeof(T), value);
		return default;
	}

	/// <summary>
	/// Pops the most-recently-pushed stack frame off the data stack,
	/// removing the data stored in that frame.
	/// </summary>
	public static void PopStackFrame()
	{
		List<TempDictionary<object, object>> stack = s_stack;
		if (stack == null || stack.Count == 0)
		{
			throw new InvalidOperationException("No stack frame currently pushed.");
		}
		stack.Last().Dispose();
		stack.RemoveLast();
	}

	/// <summary>
	/// Associates the specified value with the specified key on the current stack frame.
	/// </summary>
	public static void Set(object key, object? value)
	{
		List<TempDictionary<object, object>> stack = s_stack;
		if (stack == null || stack.Count == 0)
		{
			throw new InvalidOperationException("No stack frame currently pushed.");
		}
		stack.Last()[key] = value;
	}

	/// <summary>
	/// Associates the specified value with a key based on its type for the current stack frame.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Set<T>(T value)
	{
		Set(typeof(T), value);
	}

	/// <summary>
	/// Returns the value associated with the specified key from the stack frame
	/// pushed most recently that contains that name.
	/// </summary>
	public static object? Get(object key)
	{
		List<TempDictionary<object, object>> stack = s_stack;
		if (stack == null || stack.Count == 0)
		{
			throw new InvalidOperationException("No stack frame currently pushed.");
		}
		for (int i = stack.Count - 1; i >= 0; i--)
		{
			TempDictionary<object, object> dict = stack[i];
			if (dict.TryGetValue(key, out var val))
			{
				return val;
			}
		}
		throw new InvalidOperationException($"No value with key '{key}' was pushed onto the data stack.");
	}

	/// <summary>
	/// Returns the value associated with the specified type key from the stack frame
	/// pushed most recently that contains that name.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T Get<T>()
	{
		return (T)Get(typeof(T));
	}

	/// <summary>
	/// Attempts to retrieve the value associated with the specified key from the stack frame
	/// pushed most recently that contains that name.
	/// </summary>
	public static bool TryGetValue(object key, out object? val)
	{
		List<TempDictionary<object, object>> stack = s_stack;
		if (stack != null)
		{
			for (int i = stack.Count - 1; i >= 0; i--)
			{
				TempDictionary<object, object> dict = stack[i];
				if (dict.TryGetValue(key, out val))
				{
					return true;
				}
			}
		}
		val = null;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the value associated with the specified type key from the stack frame
	/// pushed most recently that contains that type key.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool TryGetValue<T>([MaybeNullWhen(false)] out T val)
	{
		if (TryGetValue(typeof(T), out object obj))
		{
			val = (T)obj;
			return true;
		}
		val = default;
		return false;
	}

	/// <summary>
	/// Returns an object that describes the current thread's stack data.
	/// </summary>
	public static StackData GetStackData()
	{
		return new StackData(s_stack);
	}

	/// <summary>
	/// Pushes the data in the specified object onto the current thread's stack.
	/// </summary>
	public static void PushStackData(StackData stackData)
	{
		TempList<TempDictionary<object, object>> newStack = stackData.Stack;
		if (newStack == null || newStack.Count <= 0)
		{
			return;
		}
		List<TempDictionary<object, object>> curStack = s_stack ?? (s_stack = new List<TempDictionary<object, object>>());
		for (int i = 0; i < newStack.Count; i++)
		{
			curStack.Add(TempDictionary<object, object>.Alloc());
			foreach (KeyValuePair<object, object> kvp in newStack[i])
			{
				Set(kvp.Key, kvp.Value);
			}
		}
	}

	/// <summary>
	/// Pops a number of stack frames equal to the number of frames in the specified stack data.
	/// </summary>
	public static void PopStackData(StackData stackData)
	{
		if (stackData.Stack != null)
		{
			for (int i = 0; i < stackData.Stack.Count; i++)
			{
				PopStackFrame();
			}
		}
	}
}
