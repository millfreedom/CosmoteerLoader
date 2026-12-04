using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores an unordered collection of graphics primitives that are rendered in a single call in arbitrary order.
/// Adding and removing primitives from this AtlasQuadManager is extremely fast.
/// </summary>
internal class AtlasQuadManager : IDisposable
{
	/// <summary>
	/// Implements the ManagedAtlasQuad base class.
	/// </summary>
	private class InternalManagedAtlasQuad : ManagedAtlasQuad
	{
		private AtlasQuadManager? _pm;

		private int _index;

		private readonly int _subIndex;

		/// <summary>
		/// Gets the AtlasQuadManager that is managing this ManagedAtlasQuad,
		/// or null if it is no longer being managed.
		/// </summary>
		public override AtlasQuadManager? Manager => _pm;

		/// <summary>
		/// Gets or sets the actual primitive data.
		/// </summary>
		public override AtlasQuad Data
		{
			get
			{
				return _pm._lists[_subIndex][_index];
			}
			set
			{
				_pm._lists[_subIndex][_index] = value;
				_pm.ChangeCount++;
			}
		}

		/// <summary>
		/// Creates a new InternalManagedAtlasQuad.
		/// </summary>
		public InternalManagedAtlasQuad(AtlasQuadManager pm, int index, int subIndex)
		{
			_pm = pm;
			_index = index;
			_subIndex = subIndex;
		}

		/// <summary>
		/// Destroys this ManagedAtlasQuad, removing it from the AtlasQuadManager.
		/// This is equivalent to calling Manager.DestroyQuad on this primitive.
		/// </summary>
		public override void Dispose()
		{
			if (_pm != null)
			{
				InternalManagedAtlasQuad lastAtlasQuad = _pm._managedAtlasQuads[_subIndex].Last();
				if (lastAtlasQuad == this)
				{
					_pm._managedAtlasQuads[_subIndex].RemoveAt(_index);
					_pm._lists[_subIndex].RemoveAt(_index);
				}
				else
				{
					lastAtlasQuad.MoveIndex(_index);
				}
				_pm.Count--;
				_pm.ChangeCount++;
				_pm = null;
				_index = -1;
			}
		}

		/// <summary>
		/// Moves this ManagedAtlasQuad to the specified index, overwriting the primitive at that index.
		/// Once moved to its new index, it will be removed from its old index.
		/// </summary>
		private void MoveIndex(int newIndex)
		{
			_pm._managedAtlasQuads[_subIndex][newIndex] = this;
			_pm._lists[_subIndex][newIndex] = _pm._lists[_subIndex][_index];
			_pm._managedAtlasQuads[_subIndex].RemoveAt(_index);
			_pm._lists[_subIndex].RemoveAt(_index);
			_index = newIndex;
		}
	}

	private readonly Ship _ship;

	private GraphicsList<AtlasQuad>?[] _lists;

	private List<InternalManagedAtlasQuad>?[] _managedAtlasQuads;

	private readonly PerformanceMode _perfMode;

	private bool _disposed;

	/// <summary>
	/// Gets or sets the total number of quads in this AtlasQuadManager.
	/// </summary>
	public int Count { get; private set; }

	/// <summary>
	/// Gets the current number of times the quads in this AtlasQuadManager have been changed.
	/// </summary>
	public uint ChangeCount { get; private set; }

	/// <summary>
	/// Creates a new AtlasQuadManager with the default initial capacity.
	/// </summary>
	public AtlasQuadManager(Ship ship, PerformanceMode perfMode)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		_ship = ship;
		_perfMode = perfMode;
		_lists = new GraphicsList<AtlasQuad>[1];
		_lists[0] = new GraphicsList<AtlasQuad>(App.Graphics, perfMode);
		_managedAtlasQuads = new List<InternalManagedAtlasQuad>[1];
		_managedAtlasQuads[0] = new List<InternalManagedAtlasQuad>();
	}

	/// <summary>
	/// Releases the video memory allocated by this AtlasQuadManager.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this AtlasQuadManager.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (_disposed)
		{
			return;
		}
		if (disposing)
		{
			for (int i = 0; i < _lists.Length; i++)
			{
				_lists[i]?.Dispose();
			}
		}
		_disposed = true;
	}

	/// <summary>
	/// Creates a new ManagedAtlasQuad managed by this AtlasQuadManager.
	/// </summary>
	public ManagedAtlasQuad CreateQuad(AtlasQuad primitive, int subIndex)
	{
		if (subIndex >= _lists.Length)
		{
			GraphicsList<AtlasQuad>[] newLists = new GraphicsList<AtlasQuad>[subIndex + 1];
			Array.Copy(_lists, newLists, _lists.Length);
			_lists = newLists;
		}
		if (subIndex >= _managedAtlasQuads.Length)
		{
			List<InternalManagedAtlasQuad>[] newQuads = new List<InternalManagedAtlasQuad>[subIndex + 1];
			Array.Copy(_managedAtlasQuads, newQuads, _managedAtlasQuads.Length);
			_managedAtlasQuads = newQuads;
		}
		GraphicsList<AtlasQuad>[] lists = _lists;
		int num = subIndex;
		if (lists[num] == null)
		{
			lists[num] = new GraphicsList<AtlasQuad>(App.Graphics, _perfMode);
		}
		List<InternalManagedAtlasQuad>[] managedAtlasQuads = _managedAtlasQuads;
		num = subIndex;
		if (managedAtlasQuads[num] == null)
		{
			managedAtlasQuads[num] = new List<InternalManagedAtlasQuad>();
		}
		int index = _managedAtlasQuads[subIndex].Count;
		InternalManagedAtlasQuad mp = new InternalManagedAtlasQuad(this, index, subIndex);
		_managedAtlasQuads[subIndex].Add(mp);
		_lists[subIndex].Add(primitive);
		Count++;
		ChangeCount++;
		return mp;
	}

	/// <summary>
	/// Destroys the specified ManagedAtlasQuad so that it is no longer being managed by this AtlasQuadManager.
	/// </summary>
	/// <returns>Whether the specified ManagedAtlasQuad was being managed by this AtlasQuadManager.</returns>
	public bool DestroyQuad(ManagedAtlasQuad mp)
	{
		if (mp == null)
		{
			throw new ArgumentNullException("mp");
		}
		if (mp is InternalManagedAtlasQuad imp && imp.Manager == this)
		{
			imp.Dispose();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Destroys all primitives currently managed by this AtlasQuadManager.
	/// </summary>
	public void Clear()
	{
		for (int i = 0; i < _managedAtlasQuads.Length; i++)
		{
			List<InternalManagedAtlasQuad> list = _managedAtlasQuads[i];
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
	/// Draws each sub-layer list with its corresponding texture from the specified array.
	/// </summary>
	public void DrawForEachTexture(Texture[]? textures)
	{
		if (textures == null)
		{
			return;
		}
		for (int i = 0; i < textures.Length && i < _lists.Length; i++)
		{
			GraphicsList<AtlasQuad> list = _lists[i];
			if (list != null && list.Count > 0)
			{
				App.Graphics.Texture = textures[i];
				list.Draw(App.Graphics);
			}
		}
	}

	/// <summary>
	/// Draws each sub-layer list with its corresponding textures from the specified array.
	/// </summary>
	public void DrawForEachTexture((Texture Base, Texture? NormalsXY, Texture? NormalsZA)[]? textures)
	{
		if (textures == null)
		{
			return;
		}
		for (int i = 0; i < textures.Length && i < _lists.Length; i++)
		{
			GraphicsList<AtlasQuad> list = _lists[i];
			if (list != null && list.Count > 0)
			{
				App.Graphics.Texture = textures[i].Base;
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsXYTexture, textures[i].NormalsXY);
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsZATexture, textures[i].NormalsZA);
				list.Draw(App.Graphics);
			}
		}
	}
}
