using System.Collections.Generic;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Handles the creation and destruction of rendering primitives for status indicators.
/// </summary>
internal class StatusIndicatorHandler<TLocation> where TLocation : notnull
{
	private readonly Dictionary<TLocation, IManagedIndicatorHandle> _indicatorHandles = new Dictionary<TLocation, IManagedIndicatorHandle>();

	private readonly IStatusEffectDataProvider<TLocation> _dataProvider;

	public Ship Ship { get; }

	public AtlasSprite IndicatorSprite { get; }

	public StatusIndicatorHandler(Ship ship, AtlasSprite indicatorSprite, IStatusEffectDataProvider<TLocation> dataProvider)
	{
		Ship = ship;
		IndicatorSprite = indicatorSprite;
		_dataProvider = dataProvider;
	}

	/// <summary>
	/// Add an indicator at a <paramref name="location" />, if one does not exist.
	/// </summary>
	/// <param name="location"></param>
	public void AddIndicator(TLocation location)
	{
		if (!_indicatorHandles.ContainsKey(location))
		{
			Rect quadRect = Rect.CenteredOn(_dataProvider.GetLocalCenter(location, Ship), IndicatorSprite.Size);
			AtlasQuad quad = new AtlasQuad(quadRect, 0f, 0f, 1f, IndicatorSprite, Ship.WorldUniformScale);
			IManagedIndicatorHandle handle = Ship.Renderer.Indicators.CreateIndicator(in quad, IndicatorSprite.SubLayerIndex);
			_indicatorHandles.Add(location, handle);
		}
	}

	/// <summary>
	/// Remove the indicator at a <paramref name="location" />, if it exists.
	/// </summary>
	public void RemoveIndicator(TLocation location)
	{
		if (_indicatorHandles.Remove(location, out IManagedIndicatorHandle quad))
		{
			quad.Dispose();
		}
	}

	/// <summary>
	/// Removes all active indicators.
	/// </summary>
	public void ClearIndicators()
	{
		foreach (IManagedIndicatorHandle handle in _indicatorHandles.Values)
		{
			handle.Dispose();
		}
		_indicatorHandles.Clear();
	}
}
