using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Renders a ship's indicators to the screen, cycling visibility for any stacked indicators.
/// </summary>
internal class ShipIndicatorRenderer : SimpleShipComponent, IDisposable
{
	/// <summary>
	/// <inheritdoc cref="T:Cosmoteer.Ships.Rendering.IManagedIndicatorHandle" />
	/// Internal implementation.
	/// </summary>
	private class ManagedIndicatorHandle : IManagedIndicatorHandle, IDisposable
	{
		private readonly IManagedAtlasPrimitive<AtlasQuad, IndicatorQuadDynamic> _managedPrimitive;

		public ShipIndicatorRenderer? Manager { get; private set; }

		/// <summary>
		/// The frequently-changing primitive data related to indicator visibility cycling.
		/// </summary>
		public IndicatorQuadDynamic CycleData
		{
			get
			{
				return _managedPrimitive.Data2;
			}
			set
			{
				_managedPrimitive.Data2 = value;
			}
		}

		public ManagedIndicatorHandle(ShipIndicatorRenderer manager, IManagedAtlasPrimitive<AtlasQuad, IndicatorQuadDynamic> managedPrimitive)
		{
			Manager = manager;
			_managedPrimitive = managedPrimitive;
		}

		/// <summary>
		/// Disposes of this handle, removing it from its <see cref="P:Cosmoteer.Ships.Rendering.ShipIndicatorRenderer.ManagedIndicatorHandle.Manager" />.
		/// Equivalent to <see cref="M:Cosmoteer.Ships.Rendering.ShipIndicatorRenderer.DestroyIndicator(Cosmoteer.Ships.Rendering.IManagedIndicatorHandle)" />
		/// </summary>
		public void Dispose()
		{
			if (Manager != null)
			{
				List<ManagedIndicatorHandle> indicatorList = Manager.GetIndicatorList(_managedPrimitive.Data1.V1.Center.XY);
				indicatorList.Remove(this);
				_managedPrimitive.Dispose();
				UpdateCycleData(indicatorList, 0);
				Manager = null;
			}
		}
	}

	private readonly AtlasPrimitiveManager<AtlasQuad, IndicatorQuadDynamic> _primitiveManager;

	private readonly Dictionary<Vector2, List<ManagedIndicatorHandle>> _indicatorsByLocation = new Dictionary<Vector2, List<ManagedIndicatorHandle>>();

	public ShipIndicatorRenderer(Ship ship)
		: base(ship)
	{
		_primitiveManager = new AtlasPrimitiveManager<AtlasQuad, IndicatorQuadDynamic>(PerformanceMode.Dynamic, () =>
		{
		});
	}

	/// <summary>
	/// Draws the ship's indicators to the screen.
	/// </summary>
	public void Draw()
	{
		App.Graphics.SetToMaterial(GameApp.Rules.IndicatorMaterial);
		_primitiveManager.Draw(Ship.Rules.CombinedIndicatorAtlases);
	}

	/// <summary>
	/// Creates a new indicator for rendering and returns an <see cref="T:Cosmoteer.Ships.Rendering.IManagedIndicatorHandle" /> representing the added indicator.
	/// </summary>
	public IManagedIndicatorHandle CreateIndicator(in AtlasQuad quad, int subIndex)
	{
		List<ManagedIndicatorHandle> indicatorList = GetIndicatorList(quad.V1.Center.XY);
		UpdateCycleData(indicatorList, 1);
		IManagedAtlasPrimitive<AtlasQuad, IndicatorQuadDynamic> managedPrimitive = _primitiveManager.AddPrimitive(in quad, new IndicatorQuadDynamic(indicatorList.Count, indicatorList.Count + 1), subIndex);
		ManagedIndicatorHandle handle = new ManagedIndicatorHandle(this, managedPrimitive);
		indicatorList.Add(handle);
		return handle;
	}

	/// <summary>
	/// Destroys an existing indicator, removing it from rendering.
	/// Equivalent to calling <see cref="M:System.IDisposable.Dispose" /> on the handle.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">The handle was not created by a <see cref="T:Cosmoteer.Ships.Rendering.ShipIndicatorRenderer" /></exception>
	/// <exception cref="T:System.ArgumentException">The handle is not managed by this <see cref="T:Cosmoteer.Ships.Rendering.ShipIndicatorRenderer" /></exception>
	public void DestroyIndicator(IManagedIndicatorHandle handle)
	{
		if (!(handle is ManagedIndicatorHandle internalHandle))
		{
			throw new InvalidOperationException();
		}
		DestroyIndicatorInternal(internalHandle);
	}

	public void Dispose()
	{
		_primitiveManager.Dispose();
	}

	private void DestroyIndicatorInternal(ManagedIndicatorHandle handle)
	{
		ObjectDisposedException.ThrowIf(handle.Manager == null, handle);
		if (handle.Manager != this)
		{
			throw new ArgumentException("Handle is not managed by this instance", "handle");
		}
		handle.Dispose();
	}

	/// <summary>
	/// Updates the <see cref="P:Cosmoteer.Ships.Rendering.ShipIndicatorRenderer.ManagedIndicatorHandle.CycleData" /> for all handles in an <paramref name="indicatorList" />.
	/// </summary>
	/// <param name="extraSiblingCount">An extra value added to the cycle's indicator count.</param>
	private static void UpdateCycleData(List<ManagedIndicatorHandle> indicatorList, int extraSiblingCount)
	{
		int siblingCount = indicatorList.Count + extraSiblingCount;
		for (int i = 0; i < indicatorList.Count; i++)
		{
			indicatorList[i].CycleData = new IndicatorQuadDynamic(i, siblingCount);
		}
	}

	/// <summary>
	/// Gets or creates the list of handles for a <paramref name="location" />.
	/// </summary>
	private List<ManagedIndicatorHandle> GetIndicatorList(Vector2 location)
	{
		if (!_indicatorsByLocation.TryGetValue(location, out List<ManagedIndicatorHandle> list))
		{
			list = new List<ManagedIndicatorHandle>();
			_indicatorsByLocation.Add(location, list);
		}
		return list;
	}
}
