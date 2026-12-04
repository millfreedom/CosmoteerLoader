using System;

namespace Halfling.Pooling;

/// <summary>
/// Exposes methods for retaining (incrementing) and releasing (decrementing) an object's "reference count", which is the number of other objects or systems that own it.
/// An object's reference count will start at 1 upon creation. If its reference count is decrememnted to zero then the object will be destroyed.
/// </summary>
public interface IReferenceCounted : IDisposable
{
	/// <summary>
	/// Increments this object's reference count.
	/// </summary>
	/// <returns>An object whose Dispose() method will decrement this object's reference count.</returns>
	IDisposable Retain();

	/// <summary>
	/// Decrements this object's reference count.
	/// If the new reference count is 0, this object will be destroyed.
	/// </summary>
	void Release();
}
