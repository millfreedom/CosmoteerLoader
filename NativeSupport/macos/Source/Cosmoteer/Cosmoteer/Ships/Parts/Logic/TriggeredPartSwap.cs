using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that when triggered swaps the part with a different part.
/// </summary>
internal class TriggeredPartSwap : PartComponent
{
	private IComponentTriggerProvider? _trigger;

	/// <summary>
	/// Gets the rules for this TriggeredPartSwap component.
	/// </summary>
	public new TriggeredPartSwapRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<TriggeredPartSwapRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new TriggeredPartSwap component.
	/// </summary>
	public TriggeredPartSwap(TriggeredPartSwapRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
	}

	/// <summary>
	/// Called when this component has been triggered.
	/// </summary>
	private void OnTriggered(object? sender, EventArgs e)
	{
		if (Part == null)
		{
			return;
		}
		Ship ship = Ship;
		float healthFraction = Rules.NewPartHealthFraction.GetValue(Part, 1f);
		if (Rules.InheritHealthFraction)
		{
			healthFraction *= (float)Part.Health / (float)Part.Rules.MaxHealth;
		}
		TempDictionary<ID<ResourceRules>, int> inheritedResources = null;
		if (Rules.InheritResources)
		{
			inheritedResources = TempDictionary<ID<ResourceRules>, int>.Alloc();
			foreach (ResourceStorage storage in Part.Components.OfType<ResourceStorage>())
			{
				inheritedResources.TryGetValue(storage.Rules.ResourceType, out var resources);
				resources += storage.Resources;
				inheritedResources[storage.Rules.ResourceType] = resources;
			}
		}
		if (!ship.Rules.PartsByID.TryGetValue(Rules.NewPartID, out PartRules newPartRules))
		{
			throw new InvalidOperationException($"Part '{Part.Rules.ID}' has a TriggeredPartSwap to '{Rules.NewPartID}' which does not exist.");
		}
		IntRect rulesRect = new IntRect(in Rules.NewPartLocation, newPartRules.GetSize(Rules.NewPartRotation));
		IntRect shipRect = Part.Rules.GetShipRelativeRect(rulesRect, Part.Location, Part.Rotation, Part.FlipX);
		PartReplacementInfo replacementInfo = new PartReplacementInfo(newPartRules, shipRect.Location, Part.Rotation + Rules.NewPartRotation, Part.FlipX != Rules.NewPartFlip, replacePerTile: false);
		ship.Parts.RemovePart(Part, Rules.CrewAction, destroyed: false, removeDoors: false, new PartReplacementInfo?(replacementInfo));
		bool builtByPlayer = (Part.Flags & PartFlags.BuiltByPlayer) != 0;
		Part newPart = ship.Parts.CreatePart(newPartRules, shipRect.Location, replacementInfo.Info.Rotation, replacementInfo.Info.FlipX, spawnedFromDestroyed: false, builtByPlayer);
		newPart.Health = (int)((float)newPart.Health * healthFraction);
		if (Rules.InheritResources)
		{
			foreach (BaseResourceStorage storage2 in newPart.Components.OfType<BaseResourceStorage>())
			{
				int neededResources = storage2.MaxResources - storage2.Resources;
				if (neededResources > 0)
				{
					inheritedResources.TryGetValue(storage2.ResourceType, out var availableResources);
					if (availableResources > 0)
					{
						int resourceDelta = Mathx.Min(neededResources, availableResources);
						storage2.AddResources(resourceDelta);
						availableResources -= resourceDelta;
						inheritedResources[storage2.ResourceType] = availableResources;
					}
				}
			}
			inheritedResources.Dispose();
			inheritedResources = null;
		}
		if (ship.Sim.PlayerInput.DeselectPart(Part))
		{
			ship.Sim.PlayerInput.SelectPart(newPart);
		}
	}
}
