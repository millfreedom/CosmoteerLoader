using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Logging;

namespace Halfling.Graphics;

/// <summary>
/// Stores an unordered collection of graphics primitives that are rendered in a single call in arbitrary order.
/// Adding and removing primitives from this PrimitiveManager is extremely fast.
/// </summary>
public class PrimitiveManager<T> : IEnumerable<ManagedPrimitive<T>>, IEnumerable, IRenderable, IDisposable where T : unmanaged
{
	/// <summary>
	/// Implements the ManagedPrimitive base class.
	/// </summary>
	private class InternalManagedPrimitive : ManagedPrimitive<T>
	{
		private PrimitiveManager<T> _pm;

		private int _index;

		/// <summary>
		/// Gets the PrimitiveManager that is managing this ManagedPrimitive,
		/// or null if it is no longer being managed.
		/// </summary>
		public override PrimitiveManager<T> Manager => _pm;

		/// <summary>
		/// Gets or sets the actual primitive data.
		/// </summary>
		public override T Data
		{
			get
			{
				return _pm._list[_index];
			}
			set
			{
				_pm._list[_index] = value;
			}
		}

		/// <summary>
		/// Creates a new InternalManagedPrimitive.
		/// </summary>
		public InternalManagedPrimitive(PrimitiveManager<T> pm, int index)
		{
			_pm = pm;
			_index = index;
		}

		/// <summary>
		/// Destroys this ManagedPrimitive, removing it from the PrimitiveManager.
		/// This is equivalent to calling Manager.DestroyPrimitive on this primitive.
		/// </summary>
		public override void Dispose()
		{
			if (_pm != null)
			{
				List<InternalManagedPrimitive> managedPrimitives = _pm._managedPrimitives;
				InternalManagedPrimitive lastPrimitive = managedPrimitives[managedPrimitives.Count - 1];
				if (lastPrimitive == this)
				{
					_pm._managedPrimitives.RemoveAt(_index);
					_pm._list.RemoveAt(_index);
				}
				else
				{
					lastPrimitive.MoveIndex(_index);
				}
				_pm = null;
				_index = -1;
			}
		}

		/// <summary>
		/// Moves this ManagedPrimitive to the specified index, overwriting the primitive at that index.
		/// Once moved to its new index, it will be removed from its old index.
		/// </summary>
		private void MoveIndex(int newIndex)
		{
			try
			{
				_pm._managedPrimitives[newIndex] = this;
				_pm._list[newIndex] = _pm._list[_index];
			}
			catch
			{
				Logger.Log("_managedPrimitives.Count: " + _pm._managedPrimitives.Count);
				Logger.Log("newIndex: " + newIndex);
				Logger.Log("_list.Count: " + _pm._list.Count);
				Logger.Log("_index: " + _index);
				throw;
			}
			_pm._managedPrimitives.RemoveAt(_index);
			_pm._list.RemoveAt(_index);
			_index = newIndex;
		}
	}

	private readonly GraphicsList<T> _list;

	private readonly List<InternalManagedPrimitive> _managedPrimitives;

	private bool _disposed;

	/// <summary>
	/// Returns the number of primitives managed by this PrimitiveManager.
	/// </summary>
	public int Count => _list.Count;

	/// <summary>
	/// Creates a new PrimitiveManager with the default initial capacity.
	/// </summary>
	/// <param name="gfx">GraphicsManager with which to create the internal GraphicsArray.</param>
	/// <param name="perfMode">Specifies how modifications to the primitives should be optimized. This cannot be Immutable or DynamicStreaming.</param>
	public PrimitiveManager(GraphicsManager gfx, PerformanceMode perfMode)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (perfMode == PerformanceMode.Immutable || perfMode == PerformanceMode.DynamicStreaming)
		{
			throw new ArgumentException("perfMode cannot be Immutable or DynamicStreaming.", "perfMode");
		}
		_list = new GraphicsList<T>(gfx, perfMode);
		_managedPrimitives = new List<InternalManagedPrimitive>();
	}

	/// <summary>
	/// Creates a new PrimitiveManager with the specified initial capacity.
	/// </summary>
	/// <param name="gfx">GraphicsManager with which to create the internal GraphicsArray.</param>
	/// <param name="initialCapacity">The initial number of primitives that this PrimitiveManager may hold before it must resize itself.</param>
	/// <param name="perfMode">Specifies how modifications to the primitives should be optimized. This cannot be Immutable or DynamicStreaming.</param>
	public PrimitiveManager(GraphicsManager gfx, int initialCapacity, PerformanceMode perfMode)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (perfMode == PerformanceMode.Immutable || perfMode == PerformanceMode.DynamicStreaming)
		{
			throw new ArgumentException("perfMode cannot be Immutable or DynamicStreaming.", "perfMode");
		}
		_list = new GraphicsList<T>(gfx, initialCapacity, perfMode);
		_managedPrimitives = new List<InternalManagedPrimitive>(initialCapacity);
	}

	/// <summary>
	/// Releases the video memory allocated by this PrimitiveManager.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this PrimitiveManager.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (!_disposed)
		{
			if (disposing)
			{
				_list.Dispose();
			}
			_disposed = true;
		}
	}

	/// <summary>
	/// Creates a new ManagedPrimitive managed by this PrimitiveManager.
	/// </summary>
	public ManagedPrimitive<T> CreatePrimitive(T primitive)
	{
		int index = _managedPrimitives.Count;
		InternalManagedPrimitive mp = new InternalManagedPrimitive(this, index);
		_managedPrimitives.Add(mp);
		_list.Add(primitive);
		return mp;
	}

	/// <summary>
	/// Destroyes the specified ManagedPrimitive so that it is no longer being managed by this PrimitiveManager.
	/// </summary>
	/// <returns>Whether the specified ManagedPrimitive was being managed by this PrimitiveManager.</returns>
	public bool DestroyPrimitive(ManagedPrimitive<T> mp)
	{
		if (mp == null)
		{
			throw new ArgumentNullException("mp");
		}
		if (mp is InternalManagedPrimitive imp && imp.Manager == this)
		{
			imp.Dispose();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Destroys all primitives currently managed by this PrimitiveManager.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			DestroyPrimitive(_managedPrimitives[Count - 1]);
		}
	}

	/// <summary>
	/// Provides a hint to the graphics subsystem that the data in this PrimitiveManager is done being modified and thus now would be a good time to upload it to the GPU.
	/// Calling this has no semantic effect, but calling it well before this PrimitiveManager is actually rendered may improve performance.
	/// </summary>
	public void UploadHint()
	{
		_list.UploadHint();
	}

	/// <summary>
	/// Draws all of the primitives in this PrimitiveManager.
	/// </summary>
	public void Draw(GraphicsManager gfx)
	{
		_list.Draw(gfx);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ManagedPrimitives managed by this PrimitiveManager.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ManagedPrimitives managed by this PrimitiveManager.
	/// </summary>
	public IEnumerator<ManagedPrimitive<T>> GetEnumerator()
	{
		return _managedPrimitives.GetEnumerator();
	}
}
public class PrimitiveManager<T1, T2> : IEnumerable<IManagedPrimitive<T1, T2>>, IEnumerable, IRenderable, IDisposable where T1 : unmanaged where T2 : unmanaged
{
	private class InternalManagedPrimitive : IManagedPrimitive<T1, T2>, IDisposable
	{
		public PrimitiveManager<T1, T2>? Manager { get; private set; }

		public T1 Data1
		{
			get
			{
				return Manager._t1List[Index];
			}
			set
			{
				Manager._t1List[Index] = value;
			}
		}

		public T2 Data2
		{
			get
			{
				return Manager._t2List[Index];
			}
			set
			{
				Manager._t2List[Index] = value;
			}
		}

		public int Index { get; private set; }

		public InternalManagedPrimitive(PrimitiveManager<T1, T2> manager, int index)
		{
			Manager = manager;
			Index = index;
		}

		public void Dispose()
		{
			if (Manager != null)
			{
				List<InternalManagedPrimitive> managedPrimitives = Manager._managedPrimitives;
				InternalManagedPrimitive lastPrimitive = managedPrimitives[managedPrimitives.Count - 1];
				if (lastPrimitive == this)
				{
					Manager._managedPrimitives.RemoveAt(Index);
					Manager._t1List.RemoveAt(Index);
					Manager._t2List.RemoveAt(Index);
				}
				else
				{
					lastPrimitive.MoveIndex(Index);
				}
				Manager = null;
				Index = -1;
			}
		}

		private void MoveIndex(int newIndex)
		{
			Manager._managedPrimitives[newIndex] = this;
			Manager._t1List[newIndex] = Manager._t1List[Index];
			Manager._t2List[newIndex] = Manager._t2List[Index];
			Manager._t1List.RemoveAt(Index);
			Manager._t2List.RemoveAt(Index);
			Manager._managedPrimitives.RemoveAt(Index);
			Index = newIndex;
		}
	}

	private readonly GraphicsList<T1> _t1List;

	private readonly GraphicsList<T2> _t2List;

	private readonly List<InternalManagedPrimitive> _managedPrimitives;

	private bool _disposed;

	public int Count => _managedPrimitives.Count;

	public PrimitiveManager(GraphicsManager gfx, PerformanceMode perfMode1, PerformanceMode perfMode2)
	{
		ArgumentNullException.ThrowIfNull(gfx, "gfx");
		if ((perfMode1 == PerformanceMode.Immutable || perfMode1 == PerformanceMode.DynamicStreaming) ? true : false)
		{
			_ThrowInvalidPerformanceMode("perfMode1");
		}
		if ((perfMode2 == PerformanceMode.Immutable || perfMode2 == PerformanceMode.DynamicStreaming) ? true : false)
		{
			_ThrowInvalidPerformanceMode("perfMode2");
		}
		_t1List = new GraphicsList<T1>(gfx, perfMode1);
		_t2List = new GraphicsList<T2>(gfx, perfMode2);
		_managedPrimitives = new List<InternalManagedPrimitive>();
		static void _ThrowInvalidPerformanceMode(string arg)
		{
			throw new ArgumentException("Performance mode cannot be Immutable or DynamicStreaming.", arg);
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_t1List.Dispose();
			_t2List.Dispose();
			GC.SuppressFinalize(this);
			_disposed = true;
		}
	}

	public IManagedPrimitive<T1, T2> CreatePrimitive(in T1 p1, in T2 p2)
	{
		int index = _managedPrimitives.Count;
		InternalManagedPrimitive managed = new InternalManagedPrimitive(this, index);
		_managedPrimitives.Add(managed);
		_t1List.Add(p1);
		_t2List.Add(p2);
		return managed;
	}

	public bool DestroyPrimitive(IManagedPrimitive<T1, T2> managedPrimitive)
	{
		if (!(managedPrimitive is InternalManagedPrimitive managedInternal) || managedInternal.Manager != this)
		{
			return false;
		}
		managedInternal.Dispose();
		return true;
	}

	public void Clear()
	{
		while (Count > 0)
		{
			DestroyPrimitive(_managedPrimitives[Count - 1]);
		}
	}

	public void UploadHint()
	{
		_t1List.UploadHint();
		_t2List.UploadHint();
	}

	public void Draw(GraphicsManager gfx)
	{
		gfx.DrawInterleaved(_t1List.InternalArray, _t2List.InternalArray, 0, Count);
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public IEnumerator<IManagedPrimitive<T1, T2>> GetEnumerator()
	{
		return _managedPrimitives.GetEnumerator();
	}
}
