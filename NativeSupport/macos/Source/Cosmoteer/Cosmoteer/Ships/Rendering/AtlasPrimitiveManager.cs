using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores an unordered collection of graphics primitive pairs for interleaved drawing using sprite atlases.
/// </summary>
/// <typeparam name="T1">The first primitive data type.</typeparam>
/// <typeparam name="T2">The second primitive data type.</typeparam>
internal class AtlasPrimitiveManager<T1, T2> : IDisposable where T1 : unmanaged where T2 : unmanaged
{
	/// <summary>
	/// <inheritdoc cref="T:Cosmoteer.Ships.Rendering.IManagedAtlasPrimitive`2" />
	/// Internal implementation.
	/// </summary>
	private class InternalManagedAtlasPrimitive : IManagedAtlasPrimitive<T1, T2>, IDisposable
	{
		private int _listIndex;

		private readonly int _atlasSubIndex;

		public AtlasPrimitiveManager<T1, T2>? Manager { get; private set; }

		public T1 Data1
		{
			get
			{
				return T1List[_listIndex];
			}
			set
			{
				T1List[_listIndex] = value;
			}
		}

		public T2 Data2
		{
			get
			{
				return T2List[_listIndex];
			}
			set
			{
				T2List[_listIndex] = value;
			}
		}

		private GraphicsList<T1> T1List => Manager._t1Lists[_atlasSubIndex];

		private GraphicsList<T2> T2List => Manager._t2Lists[_atlasSubIndex];

		private List<InternalManagedAtlasPrimitive> ManagedList => Manager._managedPrimitives[_atlasSubIndex];

		public InternalManagedAtlasPrimitive(AtlasPrimitiveManager<T1, T2> manager, int listIndex, int atlasSubIndex)
		{
			Manager = manager;
			_listIndex = listIndex;
			_atlasSubIndex = atlasSubIndex;
		}

		/// <summary>
		/// Disposes the managed primitive, removing the primitive pair from its <see cref="P:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2.InternalManagedAtlasPrimitive.Manager" />.
		/// </summary>
		public void Dispose()
		{
			if (Manager != null)
			{
				Manager._threadSafetyCheck?.Invoke();
				InternalManagedAtlasPrimitive lastPrimitive = ManagedList.Last();
				if (lastPrimitive == this)
				{
					ManagedList.RemoveAt(_listIndex);
					T1List.RemoveAt(_listIndex);
					T2List.RemoveAt(_listIndex);
				}
				else
				{
					lastPrimitive.MoveIndex(_listIndex);
				}
				Manager.Count--;
				Manager = null;
				_listIndex = -1;
			}
		}

		/// <summary>
		/// Moves the managed primitive and its pair to a new index, overwriting the previous data at that index.
		/// </summary>
		private void MoveIndex(int newIndex)
		{
			ManagedList[newIndex] = this;
			T1List[newIndex] = T1List[_listIndex];
			T2List[newIndex] = T2List[_listIndex];
			T1List.RemoveAt(_listIndex);
			T2List.RemoveAt(_listIndex);
			ManagedList.RemoveAt(_listIndex);
			_listIndex = newIndex;
		}
	}

	private GraphicsList<T1>?[] _t1Lists;

	private GraphicsList<T2>?[] _t2Lists;

	private List<InternalManagedAtlasPrimitive>?[] _managedPrimitives;

	private readonly PerformanceMode _performanceMode;

	private Action? _threadSafetyCheck;

	private bool _disposed;

	/// <summary>
	/// The number of primitive pairs being managed.
	/// </summary>
	public int Count { get; private set; }

	public AtlasPrimitiveManager(PerformanceMode performanceMode, Action? threadSafetyCheck = null)
	{
		_performanceMode = performanceMode;
		_t1Lists = new GraphicsList<T1>[1];
		_t1Lists[0] = new GraphicsList<T1>(App.Graphics, performanceMode);
		_t2Lists = new GraphicsList<T2>[1];
		_t2Lists[0] = new GraphicsList<T2>(App.Graphics, performanceMode);
		_managedPrimitives = new List<InternalManagedAtlasPrimitive>[1];
		_managedPrimitives[0] = new List<InternalManagedAtlasPrimitive>();
	}

	/// <summary>
	/// Disposes the <see cref="T:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2" />, releasing any allocated video memory.
	/// </summary>
	public void Dispose()
	{
		if (!_disposed)
		{
			for (int i = 0; i < _t1Lists.Length; i++)
			{
				_t1Lists[i]?.Dispose();
				_t2Lists[i]?.Dispose();
			}
			_disposed = true;
		}
	}

	/// <summary>
	/// Adds a new primitive pair and returns the <see cref="T:Cosmoteer.Ships.Rendering.IManagedAtlasPrimitive`2" /> representing them.
	/// </summary>
	/// <param name="subIndex">The atlas sub-index of the pair's sprite.</param>
	public IManagedAtlasPrimitive<T1, T2> AddPrimitive(in T1 p1, in T2 p2, int subIndex)
	{
		_threadSafetyCheck?.Invoke();
		_EnsureListsAreInitialised();
		int index = _managedPrimitives[subIndex].Count;
		InternalManagedAtlasPrimitive managedPrimitive = new InternalManagedAtlasPrimitive(this, index, subIndex);
		_managedPrimitives[subIndex].Add(managedPrimitive);
		_t1Lists[subIndex].Add(p1);
		_t2Lists[subIndex].Add(p2);
		Count++;
		return managedPrimitive;
		void _EnsureListsAreInitialised()
		{
			if (subIndex >= _t1Lists.Length)
			{
				_ExpandArray<GraphicsList<T1>>(ref _t1Lists);
				_ExpandArray<GraphicsList<T2>>(ref _t2Lists);
				_ExpandArray<List<InternalManagedAtlasPrimitive>>(ref _managedPrimitives);
			}
			GraphicsList<T1>[] t1Lists = _t1Lists;
			int num = subIndex;
			if (t1Lists[num] == null)
			{
				t1Lists[num] = new GraphicsList<T1>(App.Graphics, _performanceMode);
			}
			GraphicsList<T2>[] t2Lists = _t2Lists;
			num = subIndex;
			if (t2Lists[num] == null)
			{
				t2Lists[num] = new GraphicsList<T2>(App.Graphics, _performanceMode);
			}
			List<InternalManagedAtlasPrimitive>[] managedPrimitives = _managedPrimitives;
			num = subIndex;
			if (managedPrimitives[num] == null)
			{
				managedPrimitives[num] = new List<InternalManagedAtlasPrimitive>();
			}
		}
		void _ExpandArray<T>(ref T[] arr)
		{
			T[] newArray = new T[subIndex + 1];
			Array.Copy(arr, newArray, arr.Length);
			arr = newArray;
		}
	}

	/// <summary>
	/// Removes the primitive pair represented by a <see cref="T:Cosmoteer.Ships.Rendering.IManagedAtlasPrimitive`2" />.
	/// </summary>
	/// <returns>Whether the removal succeeded.</returns>
	public bool RemovePrimitive(IManagedAtlasPrimitive<T1, T2> managedPrimitive)
	{
		ArgumentNullException.ThrowIfNull(managedPrimitive, "managedPrimitive");
		_threadSafetyCheck?.Invoke();
		if (!(managedPrimitive is InternalManagedAtlasPrimitive internalManagedPrimitive))
		{
			return false;
		}
		internalManagedPrimitive.Dispose();
		return true;
	}

	/// <summary>
	/// Clears the <see cref="T:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2" />, removing all managed primitive pairs.
	/// </summary>
	public void Clear()
	{
		_threadSafetyCheck?.Invoke();
		for (int i = 0; i < _managedPrimitives.Length; i++)
		{
			List<InternalManagedAtlasPrimitive> list = _managedPrimitives[i];
			if (list != null)
			{
				while (list.Count > 0)
				{
					list.Last().Dispose();
				}
			}
		}
	}

	/// <summary>
	/// Draw the managed primitive pairs by sub-index, using a collection of atlases.
	/// </summary>
	public void Draw(Texture[]? atlases)
	{
		if (atlases == null)
		{
			return;
		}
		for (int i = 0; i < atlases.Length && i < _t1Lists.Length; i++)
		{
			GraphicsList<T1> t1List = _t1Lists[i];
			GraphicsList<T2> t2List = _t2Lists[i];
			if (t1List != null && t1List.Count > 0)
			{
				App.Graphics.Texture = atlases[i];
				App.Graphics.DrawInterleaved(t1List.InternalArray, t2List.InternalArray, 0, t1List.Count);
			}
		}
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2.Draw(Halfling.Graphics.Texture[])" />
	public void Draw((Texture Base, Texture? NormalsXY, Texture? NormalsZA)[]? atlases)
	{
		if (atlases == null)
		{
			return;
		}
		for (int i = 0; i < atlases.Length && i < _t1Lists.Length; i++)
		{
			GraphicsList<T1> t1List = _t1Lists[i];
			GraphicsList<T2> t2List = _t2Lists[i];
			if (t1List != null && t1List.Count > 0)
			{
				App.Graphics.Texture = atlases[i].Base;
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsXYTexture, atlases[i].NormalsXY);
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsZATexture, atlases[i].NormalsZA);
				App.Graphics.DrawInterleaved(t1List.InternalArray, t2List.InternalArray, 0, t1List.Count);
			}
		}
	}
}
