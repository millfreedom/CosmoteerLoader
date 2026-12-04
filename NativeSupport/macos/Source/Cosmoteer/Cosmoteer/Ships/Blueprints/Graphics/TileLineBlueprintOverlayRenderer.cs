using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Renders the line and text overlays for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValueRules" /> components in blueprint mode.
/// </summary>
internal class TileLineBlueprintOverlayRenderer : IBlueprintOverlayRenderer, IDisposable
{
	private readonly record struct DrawData(PartTileLineScoreValueRules Rules, Quad? LineQuad, Vector2? ShipTextLocation, float Score);

	private static readonly TextRenderer s_textRenderer = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
	{
		Font = WidgetRules.Instance.ShadowFont,
		Color = WidgetRules.Instance.Label.TextRenderer.Color,
		OversizeMode = OversizeMode.None,
		FontSize = 16,
		XmlFormatting = true,
		UseOrthographicTransforms = true
	};

	private readonly List<DrawData> _drawData = new List<DrawData>();

	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags)
	{
		_drawData.Clear();
		UpdatePrimaryLines(ship, parts);
		UpdateObstructedSecondaryLines(ship, (from d in parts
			where d.Part != null
			select d.Part).ToHashSet());
	}

	public void DrawEarly(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Draw(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void DrawLate(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		DrawOverlay(ship);
	}

	public void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Dispose()
	{
	}

	public void DrawOverlay(Ship ship)
	{
		s_textRenderer.FontScale = GuiRoot.GlobalUIScale;
		s_textRenderer.HAlignment = HAlignment.Center;
		s_textRenderer.VAlignment = VAlignment.Center;
		foreach (DrawData drawData in _drawData)
		{
			_TryDrawQuad(drawData);
			_TryDrawText(drawData);
		}
		static void _TryDrawQuad(DrawData data)
		{
			Quad? lineQuad = data.LineQuad;
			if (lineQuad.HasValue)
			{
				Quad quad = lineQuad.GetValueOrDefault();
				App.Graphics.SetToMaterial(data.Rules.BlueprintMaterial);
				App.Graphics.Draw(in quad);
			}
		}
		void _TryDrawText(DrawData data)
		{
			Vector2? shipTextLocation = data.ShipTextLocation;
			if (shipTextLocation.HasValue)
			{
				Vector2 shipLocation = shipTextLocation.GetValueOrDefault();
				float? fractionalTextValueBasis = data.Rules.FractionalTextValueBasis;
				float num;
				if (fractionalTextValueBasis.HasValue)
				{
					float secondaryBasis = fractionalTextValueBasis.GetValueOrDefault();
					num = data.Score / secondaryBasis * data.Rules.FractionalTextValueScaleFactor;
				}
				else
				{
					num = 0f;
				}
				float secondaryValue = num;
				float score = data.Score * data.Rules.TextValueScaleFactor;
				string text = Strings.FormatText(data.Rules.ValueTextFormatKey, score, secondaryValue);
				Vector2 screenLocation = ship.Sim.Viewport.TransformScreenPointFromWorld(ship.TransformPointToWorld(shipLocation));
				s_textRenderer.Text = text;
				s_textRenderer.Rect = new IntRect((IntVector2)screenLocation, in IntVector2.One);
				s_textRenderer.Draw();
			}
		}
	}

	/// <summary>
	/// Adds draw data for any lines on the primary parts.
	/// </summary>
	private void UpdatePrimaryLines(Ship ship, IReadOnlyList<PartOverlayRenderData> parts)
	{
		foreach (PartOverlayRenderData part in parts)
		{
			_GetLinesFromRules(part.Info);
		}
		void _GetLinesFromRules(PartInfo info)
		{
			foreach (PartTileLineScoreValueRules lineRules in info.Rules.GetComponentsRecursive().OfType<PartTileLineScoreValueRules>())
			{
				AddDrawData(ship, info, lineRules);
			}
		}
	}

	/// <summary>
	/// Adds draw data for any existing lines that would be occluded by the primary parts.
	/// </summary>
	private void UpdateObstructedSecondaryLines(Ship ship, HashSet<BlueprintPart> primaryParts)
	{
		foreach (BlueprintPart bpPart in ship.BlueprintParts)
		{
			foreach (BlueprintPartTileLineScoreValue bpLine in bpPart.Components.OfType<BlueprintPartTileLineScoreValue>())
			{
				if (bpLine.BlockingPart != null && primaryParts.Contains(bpLine.BlockingPart))
				{
					AddDrawData(bpLine);
				}
			}
		}
	}

	private void AddDrawData(BlueprintPartTileLineScoreValue line)
	{
		Vector2 cellCenter = (Vector2)PartTileLineScoreValueRules.GetShipRelativeCell(in line.Rules.Line, line.Part) + Vector2.Half;
		Quad? lineQuad = ((line.Rules.BlueprintMaterial != null) ? new Quad?(BuildLineQuad(line.Rules, cellCenter, line.LineData.ScoredTiles, line.Part.Location, line.Part.Rotation, line.Part.FlipX)) : ((Quad?)null));
		Vector2? shipTextLocation = ((line.Rules.ValueTextFormatKey != null) ? new Vector2?(cellCenter) : ((Vector2?)null));
		if (lineQuad.HasValue || shipTextLocation.HasValue)
		{
			_drawData.Add(new DrawData(line.Rules, lineQuad, shipTextLocation, line.Value));
		}
	}

	private void AddDrawData(Ship ship, PartInfo partInfo, PartTileLineScoreValueRules rules)
	{
		(int, float) lineData = rules.CalculateLineData(in rules.Line, partInfo.Rules, partInfo.Location, partInfo.Rotation, partInfo.FlipX, _GetPartAt, out var _);
		Vector2 cellCenter = (Vector2)PartTileLineScoreValueRules.GetShipRelativeCell(in rules.Line, partInfo.Rules, partInfo.Location, partInfo.Rotation, partInfo.FlipX) + Vector2.Half;
		Quad? lineQuad = ((rules.BlueprintMaterial != null) ? new Quad?(BuildLineQuad(rules, cellCenter, lineData.Item1, partInfo.Location, partInfo.Rotation, partInfo.FlipX)) : ((Quad?)null));
		Vector2? shipTextLocation = ((rules.ValueTextFormatKey != null) ? new Vector2?(cellCenter) : ((Vector2?)null));
		if (lineQuad.HasValue || shipTextLocation.HasValue)
		{
			_drawData.Add(new DrawData(rules, lineQuad, shipTextLocation, lineData.Item2));
		}
		PartInfo? _GetPartAt(IntVector2 cell, PartRectType rectType)
		{
			return ship.BlueprintParts[cell, rectType];
		}
	}

	private static Quad BuildLineQuad(PartTileLineScoreValueRules rules, Vector2 startCellCenter, int length, IntVector2 partLocation, int partRotation, bool flipX)
	{
		Vector2 direction = PartTileLineScoreValueRules.GetShipRelativeDirection(in rules.Line, partRotation, flipX);
		Vector2 lineStart = startCellCenter - direction / 2f;
		Vector2 lineEnd = lineStart + direction * (float)length;
		Vector2 expandDirection = direction.Perp() / 2f * rules.BlueprintLineWidthScale;
		float endScoreFactor = Mathx.Pow(Mathx.InverseLerp(rules.Line.MaxTiles, 0f, length), rules.Falloff);
		Color startColor = Color.White;
		Color white = Color.White;
		white.A = endScoreFactor;
		Color endColor = white;
		return new Quad
		{
			V1 = new Vert(lineStart - expandDirection, startColor),
			V2 = new Vert(lineEnd - expandDirection, endColor),
			V3 = new Vert(lineStart + expandDirection, startColor),
			V4 = new Vert(lineEnd + expandDirection, endColor)
		};
	}
}
