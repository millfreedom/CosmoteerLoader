using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Handles processing and overlay drawing of active <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintNetworkValueOverlayRules" /> objects.
/// </summary>
internal class NetworkBlueprintValueOverlayHandler : IDisposable
{
	private class ProvidedSignals : Dictionary<ID<BlueprintNetworkOverlaySignalRules>, SignalSourceLocation>
	{
		public void AddOrUpdate(ID<BlueprintNetworkOverlaySignalRules> signal, bool upstream, bool downstream)
		{
			if (TryGetValue(signal, out var sourceLocation))
			{
				base[signal] = new SignalSourceLocation(sourceLocation.Upstream | upstream, sourceLocation.Downstream | downstream);
			}
			else
			{
				base[signal] = new SignalSourceLocation(upstream, downstream);
			}
		}
	}

	/// <summary>
	/// The subnetwork-relative position of a signal's source(s).
	/// </summary>
	/// <param name="Upstream">Whether the subnetwork is visible to the signal source.</param>
	/// <param name="Downstream">Whether the signal source is visible to the subnetwork.</param>
	private record struct SignalSourceLocation(bool Upstream, bool Downstream);

	private record struct HighlightDrawData(Rect Rect, Color? Fill, Color? Border);

	private record struct ValueTextData(Vector2 Location, string Text);

	private readonly Dictionary<PartSubnetwork<BlueprintPart, BlueprintPartComponent>, ProvidedSignals> _providedSubnetSignals = new Dictionary<PartSubnetwork<BlueprintPart, BlueprintPartComponent>, ProvidedSignals>();

	private readonly List<HighlightDrawData> _drawData = new List<HighlightDrawData>();

	private readonly List<ValueTextData> _textData = new List<ValueTextData>();

	private GraphicsList<Seg>? _borderSegments;

	public void Refresh(Ship ship, IReadOnlyList<PartOverlayRenderData> primaryParts)
	{
		RefreshProvidedSignals(ship, primaryParts);
		RefreshSignalReceivers(ship);
	}

	public void Draw(Ship ship, GraphicsList<Quad> quadList)
	{
		if (_drawData.Count != 0)
		{
			DrawHighlights(quadList);
			DrawText(ship);
		}
	}

	public void Dispose()
	{
		_borderSegments?.Dispose();
	}

	public static void DrawForPart(BlueprintPart part)
	{
		StringBuilder overlayText = null;
		Rect rect = part.Rect;
		bool first = true;
		foreach (PartComponentRules baseRules in part.Rules.Components)
		{
			if (!(baseRules is BlueprintNetworkValueOverlayRules { DrawOnHover: not false } receiverRules))
			{
				continue;
			}
			if (overlayText == null)
			{
				overlayText = new StringBuilder();
			}
			AppendValueText(overlayText, part, receiverRules);
			if (!first)
			{
				continue;
			}
			Color? fillColor = receiverRules.FillColor;
			if (!fillColor.HasValue)
			{
				fillColor = receiverRules.BorderColor;
				if (!fillColor.HasValue)
				{
					continue;
				}
			}
			App.Graphics.SetToMaterial(null);
			fillColor = receiverRules.FillColor;
			if (fillColor.HasValue)
			{
				Color fill = fillColor.GetValueOrDefault();
				App.Graphics.Draw<Quad>(new Quad(rect, fill));
			}
			fillColor = receiverRules.BorderColor;
			if (fillColor.HasValue)
			{
				Color border = fillColor.GetValueOrDefault();
				App.Graphics.Draw<Seg>(new Seg(rect.LeftEdge, border));
				App.Graphics.Draw<Seg>(new Seg(rect.TopEdge, border));
				App.Graphics.Draw<Seg>(new Seg(rect.RightEdge, border));
				App.Graphics.Draw<Seg>(new Seg(rect.BottomEdge, border));
			}
			first = false;
		}
		if (overlayText != null)
		{
			Vector2 textLoc = part.Ship.Sim.Viewport.TransformScreenPointFromWorld(part.Ship.DetTransformPointToWorld(rect.Center));
			BaseSelectionState.DrawText(textLoc, overlayText.ToString(), HAlignment.Center, VAlignment.Center, background: false);
		}
	}

	private void RefreshProvidedSignals(Ship ship, IReadOnlyList<PartOverlayRenderData> primaryParts)
	{
		_providedSubnetSignals.Clear();
		foreach (PartOverlayRenderData data in primaryParts)
		{
			if (data.Part != null)
			{
				AddSignalsFromPart(data.Part);
			}
		}
	}

	private void RefreshSignalReceivers(Ship ship)
	{
		_drawData.Clear();
		_textData.Clear();
		foreach (BlueprintPart part in ship.BlueprintParts)
		{
			AddReceiversFromPart(part);
		}
	}

	private void DrawHighlights(GraphicsList<Quad> quadList)
	{
		_borderSegments?.Clear();
		if (_borderSegments == null)
		{
			_borderSegments = new GraphicsList<Seg>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (HighlightDrawData data in _drawData)
		{
			Color? fill = data.Fill;
			if (fill.HasValue)
			{
				Color fill2 = fill.GetValueOrDefault();
				quadList.Add(new Quad(data.Rect, fill2));
			}
			fill = data.Border;
			if (fill.HasValue)
			{
				Color border = fill.GetValueOrDefault();
				_borderSegments.Add(new Seg(data.Rect.LeftEdge, border));
				_borderSegments.Add(new Seg(data.Rect.TopEdge, border));
				_borderSegments.Add(new Seg(data.Rect.RightEdge, border));
				_borderSegments.Add(new Seg(data.Rect.BottomEdge, border));
			}
		}
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw(quadList);
		App.Graphics.Draw(_borderSegments);
	}

	private void DrawText(Ship ship)
	{
		foreach (ValueTextData data in _textData)
		{
			Vector2 textLoc = ship.Sim.Viewport.TransformScreenPointFromWorld(ship.TransformPointToWorld(data.Location));
			BaseSelectionState.DrawText(textLoc, data.Text, HAlignment.Center, VAlignment.Center, background: false);
		}
	}

	private void AddSignalsFromPart(BlueprintPart part)
	{
		foreach (PartComponentRules baseRules in part.Rules.Components)
		{
			if (!(baseRules is BlueprintNetworkOverlaySignalRules signalRules))
			{
				continue;
			}
			ComponentNode<BlueprintPart, BlueprintPartComponent> node = part.GetComponent<IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>>(signalRules.SignalThroughNode).NetworkNode;
			if (node?.Subnetwork == null)
			{
				continue;
			}
			_AddProvidedSignal(node.Subnetwork, signalRules.Signal, upstream: true, downstream: true);
			foreach (PartSubnetwork<BlueprintPart, BlueprintPartComponent> downstreamSubnet in node.Subnetwork.GetAllDownstreamSubnetworks())
			{
				_AddProvidedSignal(downstreamSubnet, signalRules.Signal, upstream: true, downstream: false);
			}
			foreach (PartSubnetwork<BlueprintPart, BlueprintPartComponent> upstreamSubnet in node.Subnetwork.GetAllUpstreamSubnetworks())
			{
				_AddProvidedSignal(upstreamSubnet, signalRules.Signal, upstream: false, downstream: true);
			}
		}
		void _AddProvidedSignal(PartSubnetwork<BlueprintPart, BlueprintPartComponent> subnet, ID<BlueprintNetworkOverlaySignalRules> signal, bool upstream, bool downstream)
		{
			if (!_providedSubnetSignals.TryGetValue(subnet, out ProvidedSignals signals))
			{
				signals = new ProvidedSignals();
				_providedSubnetSignals[subnet] = signals;
			}
			signals.AddOrUpdate(signal, upstream, downstream);
		}
	}

	private void AddReceiversFromPart(BlueprintPart part)
	{
		StringBuilder overlayText = null;
		bool first = true;
		foreach (PartComponentRules baseRules in part.Rules.Components)
		{
			if (!(baseRules is BlueprintNetworkValueOverlayRules receiverRules))
			{
				continue;
			}
			ComponentNode<BlueprintPart, BlueprintPartComponent> node = part.GetComponent<IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>>(receiverRules.SignalThroughNode).NetworkNode;
			if (node?.Subnetwork == null || !_IsAnySignalled(node.Subnetwork, receiverRules))
			{
				continue;
			}
			if (overlayText == null)
			{
				overlayText = new StringBuilder();
			}
			AppendValueText(overlayText, part, receiverRules);
			if (!first)
			{
				continue;
			}
			Color? fillColor = receiverRules.FillColor;
			if (!fillColor.HasValue)
			{
				fillColor = receiverRules.BorderColor;
				if (!fillColor.HasValue)
				{
					continue;
				}
			}
			_drawData.Add(new HighlightDrawData(part.Rect, receiverRules.FillColor, receiverRules.BorderColor));
			first = false;
		}
		if (overlayText != null)
		{
			_textData.Add(new ValueTextData(((Rect)part.Rect).Center, overlayText.ToString()));
		}
		bool _IsAnySignalled(PartSubnetwork<BlueprintPart, BlueprintPartComponent> subnet, BlueprintNetworkValueOverlayRules blueprintNetworkValueOverlayRules)
		{
			if (!_providedSubnetSignals.TryGetValue(subnet, out ProvidedSignals signals))
			{
				return false;
			}
			ID<BlueprintNetworkOverlaySignalRules>[] validSignals = blueprintNetworkValueOverlayRules.ValidSignals;
			foreach (ID<BlueprintNetworkOverlaySignalRules> validSignal in validSignals)
			{
				if (_IsSignalled(signals, validSignal, blueprintNetworkValueOverlayRules.AllowUpstreamSignals, blueprintNetworkValueOverlayRules.AllowDownstreamSignals))
				{
					return true;
				}
			}
			return false;
		}
		static bool _IsSignalled(ProvidedSignals signals, ID<BlueprintNetworkOverlaySignalRules> signal, bool allowUpstream, bool allowDownstream)
		{
			if (!signals.TryGetValue(signal, out var sourceLocation))
			{
				return false;
			}
			if (!(sourceLocation.Upstream & allowUpstream))
			{
				return sourceLocation.Downstream & allowDownstream;
			}
			return true;
		}
	}

	private static void AppendValueText(StringBuilder sb, BlueprintPart part, BlueprintNetworkValueOverlayRules receiverRules)
	{
		float value = part.GetComponent<IComponentValueProvider>(receiverRules.ValueSource).Value * receiverRules.ValueScale;
		if (sb.Length > 0)
		{
			sb.Append('\n');
		}
		sb.Append(Strings.FormatText(receiverRules.FormatKey, value));
	}
}
