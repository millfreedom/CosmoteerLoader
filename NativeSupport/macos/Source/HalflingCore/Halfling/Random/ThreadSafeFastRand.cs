using System.Runtime.CompilerServices;
using System.Threading;

namespace Halfling.Random;

/// <summary>
/// Extends FastRand to guarantee that random number generator state will not be corrupted when used by multiple threads simultaneously.
/// </summary>
public class ThreadSafeFastRand : FastRand
{
	private int _mutex;

	/// <summary>
	/// Creates a new pseudorandom number generator seeded based on the current time and other unpredictable factors.
	/// </summary>
	public ThreadSafeFastRand()
	{
	}

	/// <summary>
	/// Creates a new pseudorandom number generator seeded to the specified value.
	/// </summary>
	public ThreadSafeFastRand(ulong seed)
		: base(seed)
	{
	}

	/// <summary>
	/// Creates a new pseudorandom number generator seeded to the specified internal state values.
	/// </summary>
	public ThreadSafeFastRand(ulong a, ulong b)
		: base(a, b)
	{
	}

	/// <summary>
	/// Sets the specified out parameters with the current internal state of this pseudorandom number generator.
	/// </summary>
	public override void GetState(out ulong a, out ulong b)
	{
		EnterMutex();
		base.GetState(out a, out b);
		ExitMutex();
	}

	/// <summary>
	/// Sets the internal state of this pseudorandom number generate to the specified values.
	/// </summary>
	public override void SetState(ulong a, ulong b)
	{
		EnterMutex();
		base.SetState(a, b);
		ExitMutex();
	}

	/// <summary>
	/// Reseeds this pseudorandom number generator to the specified seed value.
	/// </summary>
	public override void Reseed(ulong seed)
	{
		EnterMutex();
		base.Reseed(seed);
		ExitMutex();
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer.
	/// </summary>
	public override ulong UInt64()
	{
		EnterMutex();
		ulong ret = base.UInt64();
		ExitMutex();
		return ret;
	}

	/// <summary>
	/// Enters the thread-exclusive mutex region.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void EnterMutex()
	{
		while (Interlocked.CompareExchange(ref _mutex, 1, 0) == 0)
		{
		}
	}

	/// <summary>
	/// Exits the thread-exclusive mutex region.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void ExitMutex()
	{
	}
}
