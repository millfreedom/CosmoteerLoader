using System;
using Halfling.Random;

namespace Halfling.Pooling;

/// <summary>
/// An IntRouletteWheel that is used only for short durations and then recycled for reuse later.
/// Call TempIntRouletteWheel.Alloc() to get a temporary RouletteWheel, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempIntRouletteWheel<T> : IntRouletteWheel<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempIntRouletteWheel()
	{
		ObjectPool<TempIntRouletteWheel<T>>.Allocator = () => new TempIntRouletteWheel<T>();
		ObjectPool<TempIntRouletteWheel<T>>.Deinitializer = (TempIntRouletteWheel<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempIntRouletteWheel()
	{
	}

	/// <summary>
	/// Returns a new TempIntRouletteWheel, allocating it if necessary.
	/// </summary>
	public static TempIntRouletteWheel<T> Alloc()
	{
		return ObjectPool<TempIntRouletteWheel<T>>.Alloc();
	}

	/// <summary>
	/// Clears this TempIntRouletteWheel and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempIntRouletteWheel<T>>.Recycle(this);
	}
}
