using System;
using Halfling.Random;

namespace Halfling.Pooling;

/// <summary>
/// A FloatRouletteWheel that is used only for short durations and then recycled for reuse later.
/// Call TempFloatRouletteWheel.Alloc() to get a temporary RouletteWheel, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempFloatRouletteWheel<T> : FloatRouletteWheel<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempFloatRouletteWheel()
	{
		ObjectPool<TempFloatRouletteWheel<T>>.Allocator = () => new TempFloatRouletteWheel<T>();
		ObjectPool<TempFloatRouletteWheel<T>>.Deinitializer = (TempFloatRouletteWheel<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempFloatRouletteWheel()
	{
	}

	/// <summary>
	/// Returns a new TempFloatRouletteWheel, allocating it if necessary.
	/// </summary>
	public static TempFloatRouletteWheel<T> Alloc()
	{
		return ObjectPool<TempFloatRouletteWheel<T>>.Alloc();
	}

	/// <summary>
	/// Clears this TempFloatRouletteWheel and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempFloatRouletteWheel<T>>.Recycle(this);
	}
}
