using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal class HighlightBlueprintOverlayRenderer : IBlueprintOverlayRenderer, IDisposable
{
	private readonly Dictionary<ID<PartHighlightGuiRules>, Dictionary<IntVector2, float>> _cellIntensitiesByHighlight = new Dictionary<ID<PartHighlightGuiRules>, Dictionary<IntVector2, float>>();

	private GraphicsList<Quad>? _quads;

	private GraphicsList<Seg>? _segs;

	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags)
	{
		foreach (Dictionary<IntVector2, float> cellIntensities in _cellIntensitiesByHighlight.Values)
		{
			cellIntensities.Clear();
		}
		foreach (PartOverlayRenderData partData in parts)
		{
			foreach (IHighlightOverlayAreaProvider areaProvider in partData.Info.Rules.Components.OfType<IHighlightOverlayAreaProvider>())
			{
				AddCellsFromProvider(areaProvider, partData.Info);
			}
		}
	}

	public void DrawEarly(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Draw(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void DrawLate(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		DrawAllCells();
	}

	public void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		DrawAllCells();
	}

	public void Dispose()
	{
		_quads?.Dispose();
		_segs?.Dispose();
	}

	private void DrawAllCells()
	{
		if (_cellIntensitiesByHighlight.Count == 0)
		{
			return;
		}
		_quads?.Clear();
		_segs?.Clear();
		if (_quads == null)
		{
			_quads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		if (_segs == null)
		{
			_segs = new GraphicsList<Seg>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (var (highlightID, cellIntensities) in _cellIntensitiesByHighlight)
		{
			if (cellIntensities.Count == 0)
			{
				continue;
			}
			PartHighlightGuiRules highlight = GameApp.Rules.Game.GameGui.PartHighlights[highlightID];
			foreach (KeyValuePair<IntVector2, float> item in cellIntensities)
			{
				var (cell, intensity) = item;
				Color color = highlight.Color;
				color.A *= Mathx.Lerp(highlight.AlphaOverIntensity, intensity);
				_quads.Add(new Quad(new IntRect(in cell, in IntVector2.One), color));
			}
			if (!highlight.BorderColor.HasValue || !(highlight.BorderColor.Value.A > 0f))
			{
				continue;
			}
			foreach (IntVector2 key in cellIntensities.Keys)
			{
				IntVector2 cell2 = key;
				Rect r = new Rect((Vector2)cell2, in Vector2.One);
				if (!cellIntensities.ContainsKey(new IntVector2(cell2.X - 1, cell2.Y)))
				{
					_segs.Add(new Seg(r.LeftEdge, highlight.BorderColor.Value));
				}
				if (!cellIntensities.ContainsKey(new IntVector2(cell2.X + 1, cell2.Y)))
				{
					_segs.Add(new Seg(r.RightEdge, highlight.BorderColor.Value));
				}
				if (!cellIntensities.ContainsKey(new IntVector2(cell2.X, cell2.Y - 1)))
				{
					_segs.Add(new Seg(r.TopEdge, highlight.BorderColor.Value));
				}
				if (!cellIntensities.ContainsKey(new IntVector2(cell2.X, cell2.Y + 1)))
				{
					_segs.Add(new Seg(r.BottomEdge, highlight.BorderColor.Value));
				}
			}
		}
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw(_quads);
		App.Graphics.Draw(_segs);
	}

	private void AddCellsFromProvider(IHighlightOverlayAreaProvider areaProvider, PartInfo partInfo)
	{
		ID<PartHighlightGuiRules>? highlightID = areaProvider.HighlightID;
		if (!highlightID.HasValue)
		{
			return;
		}
		ID<PartHighlightGuiRules> highlightID2 = highlightID.GetValueOrDefault();
		Dictionary<IntVector2, float> cellIntensities = GetOrCreateHighlightCellCollection(highlightID2);
		foreach (var highlightCell in areaProvider.GetHighlightCells(partInfo))
		{
			float newIntensity = highlightCell.Intensity;
			if (cellIntensities.TryGetValue(highlightCell.Cell, out var currentIntensity))
			{
				newIntensity = Mathx.Max(newIntensity, currentIntensity);
			}
			cellIntensities[highlightCell.Cell] = newIntensity;
		}
	}

	private Dictionary<IntVector2, float> GetOrCreateHighlightCellCollection(ID<PartHighlightGuiRules> highlightID)
	{
		if (!_cellIntensitiesByHighlight.TryGetValue(highlightID, out Dictionary<IntVector2, float> cellIntensities))
		{
			cellIntensities = new Dictionary<IntVector2, float>();
			_cellIntensitiesByHighlight[highlightID] = cellIntensities;
		}
		return cellIntensities;
	}
}
