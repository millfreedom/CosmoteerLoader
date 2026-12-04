using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Collections;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Contains information about changes made to a ship's resource configuration.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ResourcesUpdateInfo : ReferenceCounted, ICloneable<ResourcesUpdateInfo>, ICloneable
{
	[Serialize]
	public readonly List<ResourceTileTypeChange> TileTypeChanges = new List<ResourceTileTypeChange>();

	[Serialize]
	public readonly List<ResourceToggleChange> ConsumptionToggleChanges = new List<ResourceToggleChange>();

	[Serialize]
	public readonly List<ResourceToggleChange> SupplyToggleChanges = new List<ResourceToggleChange>();

	[Serialize]
	public readonly HashSet<SupplierTargetChange> SupplierTargetAdds = new HashSet<SupplierTargetChange>();

	[Serialize]
	public readonly HashSet<SupplierTargetChange> SupplierTargetRemoves = new HashSet<SupplierTargetChange>();

	[Serialize(Alias = "Ship")]
	private Ship? p_ship;

	/// <summary>
	/// Gets the Ship associated with this ResourcesUpdateInfo, or throws an exception if it is not associated with a ship.
	/// </summary>
	public Ship Ship => p_ship ?? throw new InvalidOperationException("ResourcesUpdateInfo isn't associated with a ship.");

	/// <summary>
	/// Gets whether this ResourcesUpdateInfo is associated with a ship.
	/// </summary>
	[MemberNotNullWhen(true, "p_ship")]
	public bool HasShip
	{
		[MemberNotNullWhen(true, "p_ship")]
		get
		{
			return p_ship != null;
		}
	}

	/// <summary>
	/// Gets whether this ResourcesUpdateInfo will make any modifications.
	/// </summary>
	public bool HasModifications
	{
		get
		{
			if (TileTypeChanges.Count <= 0 && ConsumptionToggleChanges.Count <= 0 && SupplyToggleChanges.Count <= 0 && SupplierTargetAdds.Count <= 0)
			{
				return SupplierTargetRemoves.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ResourceUpdateInfo contains any "additive" changes.
	/// </summary>
	public bool IsAdditive
	{
		get
		{
			if (!TileTypeChanges.Any((ResourceTileTypeChange ttc) => ttc.ToResourceType.HasValue) && ConsumptionToggleChanges.Count <= 0 && SupplyToggleChanges.Count <= 0)
			{
				return SupplierTargetAdds.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Sets up the recycler to work with ResourcesUpdateInfo.
	/// </summary>
	static ResourcesUpdateInfo()
	{
		ObjectPool<ResourcesUpdateInfo>.Allocator = () => new ResourcesUpdateInfo();
		ObjectPool<ResourcesUpdateInfo>.Initializer = delegate(ref ResourcesUpdateInfo rui)
		{
			rui._refCount = 1;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc/Release pattern.
	/// </summary>
	private ResourcesUpdateInfo()
	{
	}

	/// <summary>
	/// Returns whether the updates of this ResourcesUpdateInfo exactly match those in the specified other ResourcesUpdateInfo.
	/// </summary>
	public bool MatchesUpdates(ResourcesUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (Ship == other.Ship && TileTypeChanges.SequenceEqual(other.TileTypeChanges) && ConsumptionToggleChanges.SequenceEqual(other.ConsumptionToggleChanges) && SupplyToggleChanges.SequenceEqual(other.SupplyToggleChanges) && SupplierTargetAdds.SetEquals(other.SupplierTargetAdds))
		{
			return SupplierTargetRemoves.SetEquals(other.SupplierTargetRemoves);
		}
		return false;
	}

	/// <summary>
	/// Creates a copy of this ResourcesUpdateInfo.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a copy of this ResourcesUpdateInfo.
	/// </summary>
	public ResourcesUpdateInfo Clone()
	{
		ResourcesUpdateInfo ret = Alloc(Ship);
		ret.TileTypeChanges.AddRange(TileTypeChanges);
		ret.ConsumptionToggleChanges.AddRange(ConsumptionToggleChanges);
		ret.SupplyToggleChanges.AddRange(SupplyToggleChanges);
		ret.SupplierTargetAdds.AddRange(SupplierTargetAdds);
		ret.SupplierTargetRemoves.AddRange(SupplierTargetRemoves);
		return ret;
	}

	/// <summary>
	/// Removes all of the data fro this ResourcesUpdateInfo.
	/// </summary>
	public void Clear()
	{
		TileTypeChanges.Clear();
		ConsumptionToggleChanges.Clear();
		SupplyToggleChanges.Clear();
		SupplierTargetAdds.Clear();
		SupplierTargetRemoves.Clear();
	}

	/// <summary>
	/// Returns the ResourcesUpdateInfo that will revert the changes made by this ResourcesUpdateInfo.
	/// The caller will be responsible for releasing the returned ResourcesUpdateInfo.
	/// </summary>
	public ResourcesUpdateInfo Reverse()
	{
		ResourcesUpdateInfo ret = Alloc(Ship);
		foreach (ResourceTileTypeChange rttc in TileTypeChanges)
		{
			ret.TileTypeChanges.Add(rttc.Reverse());
		}
		foreach (ResourceToggleChange rtc in ConsumptionToggleChanges)
		{
			ret.ConsumptionToggleChanges.Add(rtc.Reverse());
		}
		foreach (ResourceToggleChange rtc2 in SupplyToggleChanges)
		{
			ret.SupplyToggleChanges.Add(rtc2.Reverse());
		}
		foreach (SupplierTargetChange stc in SupplierTargetAdds)
		{
			ret.SupplierTargetRemoves.Add(stc);
		}
		foreach (SupplierTargetChange stc2 in SupplierTargetRemoves)
		{
			ret.SupplierTargetAdds.Add(stc2);
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the updates in this ResourcesUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApply()
	{
		foreach (ResourceTileTypeChange rttc in TileTypeChanges)
		{
			if (Ship.Metadata.FlexResourceGridTypes.TryGetValue(rttc.ShipCell, out ID<ResourceRules> curType))
			{
				ID<ResourceRules> value = curType;
				ID<ResourceRules>? fromResourceType = rttc.FromResourceType;
				if (value != fromResourceType)
				{
					return false;
				}
			}
			else if (rttc.FromResourceType.HasValue)
			{
				return false;
			}
		}
		foreach (ResourceToggleChange rtc in ConsumptionToggleChanges)
		{
			(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(rtc.Part), rtc.ComponentID);
			if (!Ship.Metadata.ResourceConsumptionToggles.TryGetValue(key, out var curToggle))
			{
				curToggle = true;
			}
			if (curToggle != rtc.FromToggle)
			{
				return false;
			}
		}
		foreach (ResourceToggleChange rtc2 in SupplyToggleChanges)
		{
			(PartSaveData, ID<PartComponentRules>) key2 = (new PartSaveData(rtc2.Part), rtc2.ComponentID);
			if (!Ship.Metadata.ResourceSupplyToggles.TryGetValue(key2, out var curToggle2))
			{
				curToggle2 = true;
			}
			if (curToggle2 != rtc2.FromToggle)
			{
				return false;
			}
		}
		foreach (SupplierTargetChange stc in SupplierTargetAdds)
		{
			if (Ship.Metadata.ResourceSupplierTargets.Contains(new PartSaveData(stc.SupplierPart), new PartSaveData(stc.TargetPart)))
			{
				return false;
			}
		}
		foreach (SupplierTargetChange stc2 in SupplierTargetRemoves)
		{
			if (!Ship.Metadata.ResourceSupplierTargets.Contains(new PartSaveData(stc2.SupplierPart), new PartSaveData(stc2.TargetPart)))
			{
				return false;
			}
		}
		return CanApplyOptimistic();
	}

	/// <summary>
	/// Returns whether the optimistically apply-able updates in this ResourcesUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApplyOptimistic()
	{
		foreach (ResourceTileTypeChange rttc in TileTypeChanges)
		{
			Part part = Ship.Parts[rttc.ShipCell];
			if (part == null)
			{
				continue;
			}
			foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(part))
			{
				FlexResourceGrid.ResourceTile tile = frg.GetShipCellTile(rttc.ShipCell);
				if (tile != null && tile.PreferredResourceType.Displayed != rttc.FromResourceType)
				{
					return false;
				}
			}
		}
		foreach (ResourceToggleChange rtc in ConsumptionToggleChanges)
		{
			PartInfo pi = rtc.Part;
			Part part2 = pi.GetPart(Ship);
			if (part2 != null && part2.TryGetComponent<ResourceConsumer>(rtc.ComponentID, out ResourceConsumer rc) && rc.IsConsumptionEnabled.Displayed != rtc.FromToggle)
			{
				return false;
			}
		}
		foreach (ResourceToggleChange rtc2 in SupplyToggleChanges)
		{
			PartInfo pi2 = rtc2.Part;
			Part part3 = pi2.GetPart(Ship);
			if (part3 != null && part3.TryGetComponent<IToggledResourceSupplier>(rtc2.ComponentID, out IToggledResourceSupplier storage) && storage.IsAutomaticSupplyEnabled.Displayed != rtc2.FromToggle)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Applies the modifications of this update to the ship that it affects.
	/// </summary>
	public void Apply()
	{
		foreach (ResourceTileTypeChange rttc in TileTypeChanges)
		{
			Part part = Ship.Parts[rttc.ShipCell];
			if (part != null)
			{
				foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(part))
				{
					FlexResourceGrid.ResourceTile tile = frg.GetShipCellTile(rttc.ShipCell);
					if (tile != null)
					{
						tile.PreferredResourceType = new MPValue<ID<ResourceRules>?>(rttc.ToResourceType);
					}
				}
			}
			Ship.Metadata.SetFlexResourceGridType(rttc.ShipCell, rttc.ToResourceType);
		}
		foreach (ResourceToggleChange rtc in ConsumptionToggleChanges)
		{
			PartInfo pi = rtc.Part;
			Part part2 = pi.GetPart(Ship);
			if (part2 != null && part2.TryGetComponent<ResourceConsumer>(rtc.ComponentID, out ResourceConsumer rc) && rc.Rules.HasConsumptionToggle)
			{
				rc.IsConsumptionEnabled = new MPValue<bool>(rtc.ToToggle);
			}
			(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(rtc.Part), rtc.ComponentID);
			Ship.Metadata.ResourceConsumptionToggles[key] = rtc.ToToggle;
		}
		foreach (ResourceToggleChange rtc2 in SupplyToggleChanges)
		{
			PartInfo pi2 = rtc2.Part;
			Part part3 = pi2.GetPart(Ship);
			if (part3 != null && part3.TryGetComponent<IToggledResourceSupplier>(rtc2.ComponentID, out IToggledResourceSupplier storage) && storage.IsToggleable)
			{
				storage.IsAutomaticSupplyEnabled = new MPValue<bool>(rtc2.ToToggle);
			}
			(PartSaveData, ID<PartComponentRules>) key2 = (new PartSaveData(rtc2.Part), rtc2.ComponentID);
			Ship.Metadata.ResourceSupplyToggles[key2] = rtc2.ToToggle;
		}
		foreach (SupplierTargetChange stc in SupplierTargetAdds)
		{
			PartInfo supplierPI = stc.SupplierPart;
			Part supplierPart = supplierPI.GetPart(Ship);
			PartInfo targetPI = stc.TargetPart;
			Part targetPart = targetPI.GetPart(Ship);
			if (supplierPart != null && targetPart != null && supplierPart.Rules.CanBeResourceSupplierOf(targetPart.Rules))
			{
				foreach (ID<ResourceRules> resourceType in targetPart.Rules.CanBeResourceSupplierTargetForTypes)
				{
					if (!supplierPart.Rules.CanBeResourceSupplierForType(resourceType))
					{
						continue;
					}
					foreach (BaseResourceConsumer consumer in BaseResourceConsumer.GetAllOfTypeOnPart(resourceType, targetPart))
					{
						if (!consumer.IsTargetingSupplier(supplierPart))
						{
							consumer.AddSupplierTarget(supplierPart);
						}
					}
				}
			}
			Ship.Metadata.ResourceSupplierTargets.Add(new PartSaveData(supplierPI), new PartSaveData(targetPI));
		}
		foreach (SupplierTargetChange stc2 in SupplierTargetRemoves)
		{
			PartInfo supplierPI2 = stc2.SupplierPart;
			Part supplierPart2 = supplierPI2.GetPart(Ship);
			PartInfo targetPI2 = stc2.TargetPart;
			Part targetPart2 = targetPI2.GetPart(Ship);
			if (supplierPart2 != null && targetPart2 != null && supplierPart2.Rules.CanBeResourceSupplierOf(targetPart2.Rules))
			{
				foreach (ID<ResourceRules> resourceType2 in targetPart2.Rules.CanBeResourceSupplierTargetForTypes)
				{
					if (!supplierPart2.Rules.CanBeResourceSupplierForType(resourceType2))
					{
						continue;
					}
					foreach (BaseResourceConsumer consumer2 in BaseResourceConsumer.GetAllOfTypeOnPart(resourceType2, targetPart2))
					{
						if (consumer2.IsTargetingSupplier(supplierPart2))
						{
							consumer2.RemoveSupplierTarget(supplierPart2);
						}
					}
				}
			}
			Ship.Metadata.ResourceSupplierTargets.Remove(new PartSaveData(supplierPI2), new PartSaveData(targetPI2));
		}
		ApplyOptimistic();
	}

	/// <summary>
	/// Applies the optimistic modifications of this update to the ship that it affects.
	/// </summary>
	public void ApplyOptimistic()
	{
		foreach (ResourceTileTypeChange rttc in TileTypeChanges)
		{
			Part part = Ship.Parts[rttc.ShipCell];
			if (part == null)
			{
				continue;
			}
			foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(part))
			{
				FlexResourceGrid.ResourceTile tile = frg.GetShipCellTile(rttc.ShipCell);
				if (tile != null)
				{
					tile.PreferredResourceType = new MPValue<ID<ResourceRules>?>(rttc.ToResourceType, tile.PreferredResourceType.Confirmed);
				}
			}
		}
		foreach (ResourceToggleChange rtc in ConsumptionToggleChanges)
		{
			PartInfo pi = rtc.Part;
			Part part2 = pi.GetPart(Ship);
			if (part2 != null && part2.TryGetComponent<ResourceConsumer>(rtc.ComponentID, out ResourceConsumer rc))
			{
				rc.IsConsumptionEnabled = new MPValue<bool>(rtc.ToToggle, rc.IsConsumptionEnabled.Confirmed);
			}
		}
		foreach (ResourceToggleChange rtc2 in SupplyToggleChanges)
		{
			PartInfo pi2 = rtc2.Part;
			Part part3 = pi2.GetPart(Ship);
			if (part3 != null && part3.TryGetComponent<IToggledResourceSupplier>(rtc2.ComponentID, out IToggledResourceSupplier storage))
			{
				storage.IsAutomaticSupplyEnabled = new MPValue<bool>(rtc2.ToToggle, storage.IsAutomaticSupplyEnabled.Confirmed);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to set the preferred resource type of the specified flex resource tile.
	/// </summary>
	public void SetTileType(FlexResourceGrid.ResourceTile tile, ID<ResourceRules>? preferredResourceType)
	{
		if (preferredResourceType != tile.PreferredResourceType.Displayed)
		{
			TileTypeChanges.Add(new ResourceTileTypeChange(tile.ShipCell, tile.PreferredResourceType.Displayed, preferredResourceType));
		}
	}

	/// <summary>
	/// Sets all flex resource tiles to prefer the specified resource type.
	/// </summary>
	public void SetAllTileTypes(ID<ResourceRules>? preferredResourceType)
	{
		foreach (FlexResourceGrid grid in FlexResourceGrid.GetAllOnShip(Ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile in grid)
			{
				SetTileType(tile, preferredResourceType);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to set the consumption toggle state of the specified resource consumer.
	/// </summary>
	public void SetResourceConsumptionEnabled(ResourceConsumer consumer, bool enabled)
	{
		if (enabled != consumer.IsConsumptionEnabled.Displayed)
		{
			ConsumptionToggleChanges.Add(new ResourceToggleChange(consumer.Part, consumer.Rules.ID, enabled));
		}
	}

	/// <summary>
	/// Adds the necessary info to set teh supply toggle state of the specified resource storage.
	/// </summary>
	public void SetResourceSupplyEnabled(IToggledResourceSupplier storage, bool enabled)
	{
		if (enabled != storage.IsAutomaticSupplyEnabled.Displayed)
		{
			SupplyToggleChanges.Add(new ResourceToggleChange(storage.Part, storage.Rules.ID, enabled));
		}
	}

	/// <summary>
	/// Adds the necessary info to add the specified target as a targeted consumer of the specified supplier.
	/// </summary>
	public void AddSupplierTarget(Part supplier, Part target)
	{
		if (!Ship.Metadata.ResourceSupplierTargets.Contains(new PartSaveData(supplier), new PartSaveData(target)))
		{
			SupplierTargetAdds.Add(new SupplierTargetChange(supplier, target));
		}
	}

	/// <summary>
	/// Adds the necessary info to remove the specified target as a targeted consumer of the specified supplier.
	/// </summary>
	public void RemoveSupplierTarget(Part supplier, Part target)
	{
		if (Ship.Metadata.ResourceSupplierTargets.Contains(new PartSaveData(supplier), new PartSaveData(target)))
		{
			SupplierTargetRemoves.Add(new SupplierTargetChange(supplier, target));
		}
	}

	/// <summary>
	/// Removes all targeted consumers from the specified supplier.
	/// </summary>
	public void ClearSupplierTargets(Part supplier)
	{
		using TempList<BaseResourceConsumer> curTargets = TempList<BaseResourceConsumer>.Alloc();
		BaseResourceConsumer.GetSupplierTargets(supplier, curTargets);
		foreach (BaseResourceConsumer t in curTargets)
		{
			SupplierTargetChange stc = new SupplierTargetChange(supplier, t.Part);
			if (!SupplierTargetRemoves.Contains(stc))
			{
				SupplierTargetRemoves.Add(stc);
			}
		}
	}

	/// <summary>
	/// Removes all resource supplier targets.
	/// </summary>
	public void ClearAllSupplierTargets()
	{
		foreach (var (source, target) in Ship.Metadata.ResourceSupplierTargets)
		{
			SupplierTargetRemoves.Add(new SupplierTargetChange(new PartInfo(source, Ship.Rules), new PartInfo(target, Ship.Rules)));
		}
	}

	/// <summary>
	/// Returns an unused ResourcesUpdateInfo, taking one from the unused list or returning a brand new one if there are no unused.
	/// </summary>
	public static ResourcesUpdateInfo Alloc(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ResourcesUpdateInfo ret = ObjectPool<ResourcesUpdateInfo>.Alloc();
		ret.p_ship = ship;
		return ret;
	}

	/// <summary>
	/// Returns a ResourcesUpdateInfo from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public static ResourcesUpdateInfo ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		ResourcesUpdateInfo ret = ObjectPool<ResourcesUpdateInfo>.Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Clear();
		p_ship = null;
		ObjectPool<ResourcesUpdateInfo>.Recycle(this);
	}
}
