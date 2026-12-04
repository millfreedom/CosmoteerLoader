using System;
using System.Threading;

namespace Halfling.Performance;

/// <summary>
/// Caches the result of a calculation in a thread-safe manner.
/// Similar to Lazy, but allows the result to be invalidated thus forcing it to be recalculated.
/// </summary>
public class Cached<T>
{
	private readonly Func<T> _calculate;

	private Wrapper<T>? _cachedResult;

	private readonly Lock _lockObj = new Lock();

	/// <summary>
	/// Gets the cached value, or if the value is not yet cached, calculates the value and caches it.
	/// </summary>
	/// <remarks>
	/// If Invalidate() is called by another thread during a call to this property, then this property
	/// may return a slightly-stale value.
	/// </remarks>
	public T Value
	{
		get
		{
			Wrapper<T> cachedResult = _cachedResult;
			if (cachedResult != null)
			{
				return cachedResult.Value;
			}
			using (_lockObj.EnterScope())
			{
				if (_cachedResult == null)
				{
					_cachedResult = new Wrapper<T>(_calculate());
				}
				return _cachedResult.Value;
			}
		}
	}

	/// <summary>
	/// Gets whether there is currently a value cached.
	/// </summary>
	public bool HasValue => _cachedResult != null;

	/// <summary>
	/// Creates a new Cached object that uses the specified function to calculate the value when it is not cached.
	/// </summary>
	public Cached(Func<T> calculate)
	{
		if (calculate == null)
		{
			throw new ArgumentNullException("calculate");
		}
		_calculate = calculate;
	}

	/// <summary>
	/// Invalidates the cached value, if any, thus forcing it to be recalculated.
	/// </summary>
	public void Invalidate()
	{
		using (_lockObj.EnterScope())
		{
			_cachedResult = null;
		}
	}

	/// <summary>
	/// Implicitly casts a Cached object to its cached value, calculating the value if necessary.
	/// </summary>
	public static implicit operator T(Cached<T> cached)
	{
		return cached.Value;
	}
}
