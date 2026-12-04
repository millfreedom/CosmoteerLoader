using System;

namespace Halfling.Pooling;

/// <summary>
/// A Wrapper that is only used for short durations and then recycled for reuse later.
/// Call TempWrapper.Alloc() to get a temporary Wrapper, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempWrapper<T> : Wrapper<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempWrapper()
	{
		ObjectPool<TempWrapper<T>>.Allocator = () => new TempWrapper<T>();
		ObjectPool<TempWrapper<T>>.Deinitializer = (TempWrapper<T> obj) =>
		{
			obj.Value = default;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempWrapper()
		: base(default(T))
	{
	}

	/// <summary>
	/// Returns a new TempWrapper, allocating it if necessary.
	/// </summary>
	public static TempWrapper<T> Alloc()
	{
		return ObjectPool<TempWrapper<T>>.Alloc();
	}

	/// <summary>
	/// Returns a new TempWrapper initialized with the specified value, allocating it if necessary.
	/// </summary>
	public static TempWrapper<T> Alloc(T value)
	{
		TempWrapper<T> ret = Alloc();
		ret.Value = value;
		return ret;
	}

	/// <summary>
	/// Clears this TempWrapper and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempWrapper<T>>.Recycle(this);
	}
}
