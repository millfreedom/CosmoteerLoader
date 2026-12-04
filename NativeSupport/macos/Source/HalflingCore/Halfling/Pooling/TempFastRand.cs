using System;
using Halfling.Random;

namespace Halfling.Pooling;

/// <summary>
/// A FastRand that is used only for short durations and then recycled for reuse later.
/// Call TempFastRand.Alloc() to get a temporary FastRand, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempFastRand : FastRand, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempFastRand()
	{
		ObjectPool<TempFastRand>.Allocator = () => new TempFastRand();
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempFastRand()
		: base(0uL)
	{
	}

	/// <summary>
	/// Returns a TempFastRand seeded with the specified value.
	/// </summary>
	public static TempFastRand Alloc(ulong seed)
	{
		TempFastRand ret = ObjectPool<TempFastRand>.Alloc();
		ret.Reseed(seed);
		return ret;
	}

	/// <summary>
	/// Returns a TempFastRand seeded based on the current time and other unpredictable factors.
	/// </summary>
	public static TempFastRand Alloc()
	{
		return Alloc(CryptoRand.Instance.UInt64());
	}

	/// <summary>
	/// Returns a TempFastRand seeded to the specified internal state values.
	/// </summary>
	public static TempFastRand Alloc(ulong a, ulong b)
	{
		TempFastRand ret = ObjectPool<TempFastRand>.Alloc();
		ret.SetState(a, b);
		return ret;
	}

	/// <summary>
	/// Marks this TempFastRand for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempFastRand>.Recycle(this);
	}
}
