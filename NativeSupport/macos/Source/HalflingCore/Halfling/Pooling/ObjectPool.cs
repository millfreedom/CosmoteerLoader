using System;
using System.Threading;

namespace Halfling.Pooling;

/// <summary>
/// Keeps a pool of allocated-but-unused objects and prefers returning objects from that pool when possible
/// instead of allocating them from scratch.
/// </summary>
public static class ObjectPool<T> where T : class
{
	private static volatile FixedSizePool<T> s_pool = new FixedSizePool<T>(8);

	private static readonly Lock s_resizeLock = new Lock();

	/// <summary>
	/// Gets or sets the object used to allocate new object instances.
	/// This *MUST* be set for all recycled object types.
	/// </summary>
	public static Allocator<T>? Allocator;

	/// <summary>
	/// Gets or sets the initializer called on every object returned from Alloc(), regardless of
	/// whether it is newly-allocated or reused.
	/// This is optional.
	/// </summary>
	public static Initializer<T>? Initializer;

	/// <summary>
	/// Gets or sets the deinitializer called on every object passed to Recycle().
	/// This is optional.
	/// </summary>
	public static Deinitializer<T>? Deinitializer;

	/// <summary>
	/// Gets or sets the number of new objects created when there are no more recycled objects to pull from.
	/// </summary>
	public static int NewBatchCount = 1;

	/// <summary>
	/// Returns an object that is either newly-created or taken from the pool of unused objects.
	/// </summary>
	public static T Alloc()
	{
		if (Allocator == null)
		{
			throw new InvalidOperationException("Must first set the static Allocator property before calling Alloc().");
		}
		if (!s_pool.TryTake(out var ret))
		{
			for (int i = 1; i < NewBatchCount; i++)
			{
				Recycle(Allocator());
			}
			ret = Allocator();
		}
		Initializer?.Invoke(ref ret);
		return ret;
	}

	/// <summary>
	/// Puts the specified object into the pool of unused objects, letting it be reused in the future.
	/// </summary>
	public static void Recycle(T obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		Deinitializer?.Invoke(obj);
		if (s_pool.TryPut(obj))
		{
			return;
		}
		using (s_resizeLock.EnterScope())
		{
			if (!s_pool.TryPut(obj))
			{
				FixedSizePool<T> newPool = new FixedSizePool<T>(s_pool);
				bool success = newPool.TryPut(obj);
				s_pool = newPool;
			}
		}
	}
}
