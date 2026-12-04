using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Blueprints.Buffs;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Buffs;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal class BuffProviderBlueprintOverlayRenderer : IBlueprintOverlayRenderer, IDisposable
{
	private record struct ProviderData(PartInfo PartInfo, BasePartBuffProviderRules Rules);

	private record struct ReceiverData(BlueprintPart ReceiverPart, BuffType Buff, float Value);

	private record struct IncomingBuffIcon(BuffType Buff, IntRect ReceiverRect, float Value);

	private readonly List<ReceiverData> _receivers = new List<ReceiverData>();

	private readonly List<BlueprintPartBuffProvider> _incomingBuffProviders = new List<BlueprintPartBuffProvider>();

	private readonly List<IncomingBuffIcon> _incomingBuffIcons = new List<IncomingBuffIcon>();

	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags)
	{
		if (!settings.ShowBuffs || !settings.IsValid)
		{
			return;
		}
		_receivers.Clear();
		_incomingBuffProviders.Clear();
		_incomingBuffIcons.Clear();
		foreach (PartOverlayRenderData part2 in parts)
		{
			BlueprintPart part = part2.Part;
			if (part == null)
			{
				continue;
			}
			foreach (BlueprintPartBuffProvider provider in part.Components.OfType<BlueprintPartBuffProvider>())
			{
				if (_ShouldDrawProviderOverlay(provider))
				{
					GetBuffReceivers(ship, provider, _receivers, settings);
				}
			}
			HashSet<BuffType> receivableBuffs = part.Rules.ReceivableBuffs;
			if (receivableBuffs == null || receivableBuffs.Count <= 0)
			{
				continue;
			}
			foreach (BuffType buffType in part.Rules.ReceivableBuffs)
			{
				int lastCount = _incomingBuffProviders.Count;
				float? buffValue = GetBuffValueAndProviders(ship, part, buffType, _incomingBuffProviders);
				if (buffValue.HasValue)
				{
					float value = buffValue.GetValueOrDefault();
					if (_incomingBuffProviders.Count > lastCount)
					{
						_incomingBuffIcons.Add(new IncomingBuffIcon(buffType, part.PhysicalRect, value));
					}
				}
			}
		}
		_receivers.Sort((ReceiverData a, ReceiverData b) => a.Buff.IconPriority.CompareTo(b.Buff.IconPriority));
		_incomingBuffIcons.Sort((IncomingBuffIcon a, IncomingBuffIcon b) => a.Buff.IconPriority.CompareTo(b.Buff.IconPriority));
		bool _ShouldDrawProviderOverlay(BlueprintPartBuffProvider blueprintPartBuffProvider)
		{
			return BasePartBuffProviderRules.ShouldDrawProviderOverlay(blueprintPartBuffProvider, (ID<PartToggleGuiRules> id) => settings.GetToggleMode(ship, blueprintPartBuffProvider.Part, id));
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
		if (!settings.ShowBuffs || !settings.IsValid)
		{
			return;
		}
		DrawReceivers();
		foreach (BlueprintPartBuffProvider provider in _incomingBuffProviders)
		{
			BaseSelectionState.DrawRect(provider.Part.PhysicalRect, provider.Rules.BuffType.RectBorderColor, provider.Rules.BuffType.RectFillColor);
		}
		foreach (IncomingBuffIcon icon in _incomingBuffIcons)
		{
			if (TryDrawBuffIcon(ship, icon))
			{
				break;
			}
		}
	}

	public void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Dispose()
	{
	}

	private void DrawReceivers()
	{
		if (_receivers.Count == 0)
		{
			return;
		}
		using TempHashSet<BlueprintPart> drawnIcons = TempHashSet<BlueprintPart>.Alloc();
		foreach (ReceiverData receiver in _receivers)
		{
			BlueprintPart part = receiver.ReceiverPart;
			if (!drawnIcons.Contains(part) && TryDrawBuffIcon(part.Ship, new IncomingBuffIcon(receiver.Buff, part.PhysicalRect, receiver.Value)))
			{
				drawnIcons.Add(part);
			}
		}
	}

	private static bool TryDrawBuffIcon(Ship? ship, IncomingBuffIcon icon)
	{
		if (ship?.Sim == null)
		{
			return false;
		}
		Vector2 center = ((Rect)icon.ReceiverRect).Center;
		bool drew = false;
		if (icon.Buff.Icon != null)
		{
			Direction rot = ship.Sim.Camera.Rotation - (Angle)ship.WorldRotation;
			RotRect rect = RotRect.CenteredOn(in center, icon.Buff.Icon.Size, rot);
			App.Graphics.SetToMaterial(icon.Buff.Icon);
			App.Graphics.Draw<Quad>(new Quad(rect, icon.Buff.Icon));
			drew = true;
		}
		if (icon.Buff.IconTextFormatKey == null)
		{
			return drew;
		}
		float textValue = icon.Value * icon.Buff.IconTextMultiply + icon.Buff.IconTextAdd;
		if (!icon.Buff.ShowIconTextForZeroValue && textValue.Equals(0f))
		{
			return drew;
		}
		string text = Strings.FormatText(icon.Buff.IconTextFormatKey, textValue);
		Vector2 textLoc = ship.Sim.Viewport.TransformScreenPointFromWorld(ship.DetTransformPointToWorld(center));
		BaseSelectionState.DrawText(textLoc, text, HAlignment.Center, VAlignment.Center, background: false);
		return true;
	}

	private static void GetBuffReceivers(Ship ship, BlueprintPartBuffProvider sourceProvider, List<ReceiverData> receivers, IBlueprintOverlaySettingsProvider settings)
	{
		TempList<(IBuffReceiver, float)> currentReceivers = TempList<(IBuffReceiver, float)>.Alloc();
		TempStack<BlueprintPartBuffProvider> pendingProviders = TempStack<BlueprintPartBuffProvider>.Alloc();
		pendingProviders.Push(sourceProvider);
		BlueprintPartBuffProvider currentProvider;
		while (pendingProviders.TryPop(out currentProvider))
		{
			BuffType buffType = currentProvider.Rules.BuffType;
			BuffManager buffManager = ship.BlueprintParts.GetBuffManager(buffType);
			currentReceivers.Clear();
			buffManager.GetBuffReceivers(currentProvider, currentReceivers);
			foreach (var (receiver, value) in currentReceivers)
			{
				if (!(receiver is BlueprintPart receiverPart))
				{
					continue;
				}
				ReceiverData data = new ReceiverData(receiverPart, buffType, value);
				if (receivers.Contains(data))
				{
					continue;
				}
				if (receiverPart != sourceProvider.Part)
				{
					receivers.Add(data);
				}
				foreach (BlueprintPartBuffProvider provider in receiverPart.Components.OfType<BlueprintPartBuffProvider>())
				{
					if (_ShouldChainToProvider(provider, buffType))
					{
						pendingProviders.Push(provider);
					}
				}
			}
		}
		bool _ShouldChainToProvider(BlueprintPartBuffProvider blueprintPartBuffProvider, BuffType buffType2)
		{
			if (blueprintPartBuffProvider.Rules.ChainsFromBuffType == buffType2)
			{
				return BasePartBuffProviderRules.ShouldDrawProviderOverlay(blueprintPartBuffProvider, (ID<PartToggleGuiRules> id) => settings.GetToggleMode(ship, blueprintPartBuffProvider.Part, id));
			}
			return false;
		}
	}

	private static float? GetBuffValueAndProviders(Ship ship, BlueprintPart part, BuffType buffType, List<BlueprintPartBuffProvider> providers)
	{
		TempList<IBuffProvider> currentProviders = TempList<IBuffProvider>.Alloc();
		TempStack<(BlueprintPart, BuffType)> pendingReceivers = TempStack<(BlueprintPart, BuffType)>.Alloc();
		pendingReceivers.Push((part, buffType));
		bool initial = true;
		float? finalValue = null;
		(BlueprintPart, BuffType) current;
		while (pendingReceivers.TryPop(out current))
		{
			currentProviders.Clear();
			BuffManager buffManager = ship.BlueprintParts.GetBuffManager(current.Item2);
			float? value = buffManager.GetBuffProviders(current.Item1, currentProviders);
			if (initial)
			{
				finalValue = value;
				initial = false;
			}
			foreach (IBuffProvider provider in currentProviders)
			{
				if (provider is BlueprintPartBuffProvider blueprintProvider && !providers.Contains(blueprintProvider))
				{
					if (blueprintProvider.Part != part)
					{
						providers.Add(blueprintProvider);
					}
					BuffType chainedBuffType = blueprintProvider.Rules.ChainsFromBuffType;
					if (chainedBuffType != null)
					{
						pendingReceivers.Push((blueprintProvider.Part, chainedBuffType));
					}
				}
			}
		}
		return finalValue;
	}
}
