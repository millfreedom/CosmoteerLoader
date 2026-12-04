using System;
using System.Threading;

namespace Halfling.Pooling;

/// <summary>
/// The base class for reference-counted objects.
/// Contains methods for retaining (incrementing) and releasing (decrementing) an object's "reference count", which is the number of other objects or systems that own it.
/// An object's reference count will start at 1 upon creation. If its reference count is decrememnted to zero then the object will be destroyed.
/// </summary>
public abstract class ReferenceCounted : IReferenceCounted, IDisposable
{
	protected int _refCount = 1;

	/// <summary>
	/// Gets whether this object's reference count has reached zero and thus has been destroyed.
	/// </summary>
	public bool IsDestroyed => Volatile.Read(in _refCount) == 0;

	/// <summary>
	/// Increments this object's reference count.
	/// </summary>
	/// <returns>An object whose Dispose() method will decrement this object's reference count.</returns>
	public IDisposable Retain()
	{
		if (IsDestroyed)
		{
			throw new InvalidOperationException("Cannot retain an object whose reference count is zero and thus has been destroyed.");
		}
		Interlocked.Increment(ref _refCount);
		return this;
	}

	/// <summary>
	/// Decrements this object's reference count.
	/// If the new reference count is 0, this object will be destroyed.
	/// </summary>
	public void Release()
	{
		if (IsDestroyed)
		{
			throw new InvalidOperationException("Cannot further release an object whose reference count is zero and thus has been destroyed.");
		}
		int newCount = Interlocked.Decrement(ref _refCount);
		if (newCount == 0)
		{
			Destroy();
		}
		else if (newCount < 0)
		{
			throw new InvalidOperationException("Cannot further release an object whose reference count is zero and thus has been destroyed.");
		}
	}

	/// <summary>
	/// Decrements this object's reference count.
	/// If the new reference count is 0, this object will be destroyed.
	/// </summary>
	void IDisposable.Dispose()
	{
		Release();
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected abstract void Destroy();
}
