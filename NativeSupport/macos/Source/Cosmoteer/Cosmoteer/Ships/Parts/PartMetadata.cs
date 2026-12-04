using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores information about a part being added or copied to a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartMetadata : ICloneable<PartMetadata>, ICloneable
{
	/// <summary>
	/// The control groups to which the part belongs.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<int>? ControlGroups;

	/// <summary>
	/// Any UI toggles that should be set for the part.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartToggleGuiRules>, int>? UIToggles;

	/// <summary>
	/// Any UI colors that should be set for the part.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartColorGuiRules>, Color>? UIColors;

	/// <summary>
	/// The role that should be applied to a CrewSource.
	/// </summary>
	[Serialize]
	public (int ID, string? Name)? CrewSourceRole;

	/// <summary>
	/// The other parts that the CrewSource is targeting, if any.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<PartSaveData>? CrewSourceTargets;

	/// <summary>
	/// The other parts that the resource supplier is targeting, if any.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<PartSaveData>? ResourceSupplierTargets;

	/// <summary>
	/// The preferred resource types for each tile in the part. Tile coordinates are in rules-relative tiles.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<IntVector2, ID<ResourceRules>>? FlexResourceGridTypes;

	/// <summary>
	/// The resource consumption toggle states for each resource consumer in the part.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartComponentRules>, bool>? ResourceConsumptionToggles;

	/// <summary>
	/// The resource supply toggle states for each resource supplier in the part.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartComponentRules>, bool>? ResourceSupplyToggles;

	/// <summary>
	/// Parts on the same ship being targeted.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartComponentRules>, PartSaveData>? WeaponSelfTargets;

	/// <summary>
	/// Direct control bindings for weapon components.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartComponentRules>, int?>? WeaponDirectControlBindings;

	/// <summary>
	/// Custom coverage values for canonical editable weapon components.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<PartComponentRules>, WeaponCoverage>? CustomWeaponCoverages;

	/// <summary>
	/// Gets whether this PartMetadata has any actual metadata stored in it.
	/// </summary>
	public bool HasMetadata
	{
		get
		{
			if (ControlGroups == null && UIToggles == null && UIColors == null && !CrewSourceRole.HasValue && CrewSourceTargets == null && ResourceSupplierTargets == null && FlexResourceGridTypes == null && ResourceConsumptionToggles == null && ResourceSupplyToggles == null && WeaponSelfTargets == null && WeaponDirectControlBindings == null)
			{
				return CustomWeaponCoverages != null;
			}
			return true;
		}
	}

	/// <summary>
	/// Creates a new, empty, PartMetadata.
	/// </summary>
	public PartMetadata()
	{
	}

	/// <summary>
	/// Gathers the PartMetadata for the specified part.
	/// </summary>
	public PartMetadata(Ship ship, BlueprintPart part, Predicate<BlueprintPart> isCopying, bool isBlueprintMode, bool crewAssignments = true, bool resourceAssignments = true)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		PartSaveData psd = new PartSaveData(part);
		for (int i = 0; i < 10; i++)
		{
			if (ship.Metadata.PartControlGroups.TryGetValue(i, out HashSet<PartSaveData> parts) && parts.Contains(psd))
			{
				if (ControlGroups == null)
				{
					ControlGroups = new HashSet<int>();
				}
				ControlGroups.Add(i);
			}
		}
		foreach (ID<PartToggleGuiRules> id in part.Rules.UIToggleComponentsByID.Keys)
		{
			(PartSaveData, ID<PartToggleGuiRules>) key = (psd, id);
			int mode = ship.Metadata.PartUIToggleStates.Get(key, isBlueprintMode) ?? part.Rules.UIToggleComponentsByID[id].Default;
			if (UIToggles == null)
			{
				UIToggles = new Dictionary<ID<PartToggleGuiRules>, int>();
			}
			UIToggles.Add(id, mode);
		}
		foreach (ID<PartColorGuiRules> id2 in part.Rules.UIColorComponentsByID.Keys)
		{
			(PartSaveData, ID<PartColorGuiRules>) key2 = (psd, id2);
			Color color = ship.Metadata.PartUIColorValues.Get(key2, isBlueprintMode) ?? part.Rules.UIColorComponentsByID[id2].Default;
			if (UIColors == null)
			{
				UIColors = new Dictionary<ID<PartColorGuiRules>, Color>();
			}
			UIColors.Add(id2, color);
		}
		if (crewAssignments)
		{
			if (ship.Metadata.CrewSourceRoles.TryGetValue(psd, out var roleID))
			{
				string name = ship.Roles.GetRoleByID(roleID)?.Name;
				CrewSourceRole = (roleID, name);
			}
			if (ship.Metadata.CrewSourceTargets.TryGetValues(psd, out IReadOnlyCollection<PartSaveData> crewTargets))
			{
				foreach (PartSaveData targetPsd in crewTargets)
				{
					BlueprintPart targetPart = ship.BlueprintParts.GetExactPart(targetPsd);
					if (targetPart != null && isCopying(targetPart))
					{
						if (CrewSourceTargets == null)
						{
							CrewSourceTargets = new HashSet<PartSaveData>();
						}
						CrewSourceTargets.Add(GetRulesRelativeSaveData(targetPsd, new PartSaveData(part), ship.Rules));
					}
				}
			}
		}
		if (resourceAssignments)
		{
			if (ship.Metadata.ResourceSupplierTargets.TryGetValues(psd, out IReadOnlyCollection<PartSaveData> supplierTargets))
			{
				foreach (PartSaveData targetPsd2 in supplierTargets)
				{
					BlueprintPart targetPart2 = ship.BlueprintParts.GetExactPart(targetPsd2);
					if (targetPart2 != null && isCopying(targetPart2))
					{
						if (ResourceSupplierTargets == null)
						{
							ResourceSupplierTargets = new HashSet<PartSaveData>();
						}
						ResourceSupplierTargets.Add(GetRulesRelativeSaveData(targetPsd2, new PartSaveData(part), ship.Rules));
					}
				}
			}
			foreach (IntVector2 shipCell in part.Rect)
			{
				if (ship.Metadata.FlexResourceGridTypes.TryGetValue(shipCell, out ID<ResourceRules> resourceType))
				{
					IntVector2 rulesCell = part.Rules.GetRulesRelativeCell(shipCell, part.Location, part.Rotation, part.FlipX);
					if (FlexResourceGridTypes == null)
					{
						FlexResourceGridTypes = new Dictionary<IntVector2, ID<ResourceRules>>();
					}
					FlexResourceGridTypes.Add(rulesCell, resourceType);
				}
			}
			foreach (ID<PartComponentRules> id3 in from rc in part.Rules.GetComponentsRecursive().OfType<ResourceConsumerRules>()
				select rc.ID)
			{
				(PartSaveData, ID<PartComponentRules>) key3 = (new PartSaveData(part), id3);
				if (ship.Metadata.ResourceConsumptionToggles.TryGetValue(key3, out var on))
				{
					if (ResourceConsumptionToggles == null)
					{
						ResourceConsumptionToggles = new Dictionary<ID<PartComponentRules>, bool>();
					}
					ResourceConsumptionToggles[id3] = on;
				}
			}
			foreach (ID<PartComponentRules> id4 in from rc in part.Rules.GetComponentsRecursive().OfType<BaseResourceStorageRules>()
				select rc.ID)
			{
				(PartSaveData, ID<PartComponentRules>) key4 = (new PartSaveData(part), id4);
				if (ship.Metadata.ResourceSupplyToggles.TryGetValue(key4, out var on2))
				{
					if (ResourceSupplyToggles == null)
					{
						ResourceSupplyToggles = new Dictionary<ID<PartComponentRules>, bool>();
					}
					ResourceSupplyToggles[id4] = on2;
				}
			}
		}
		foreach (WeaponRules weaponRules in part.Rules.GetComponentsRecursive().OfType<WeaponRules>())
		{
			ID<PartComponentRules> id5 = weaponRules.ID;
			(PartSaveData, ID<PartComponentRules>) key5 = (new PartSaveData(part), id5);
			if (ship.Metadata.WeaponSelfTargets.TryGetValue(key5, out var targetPsd3))
			{
				BlueprintPart targetPart3 = ship.BlueprintParts.GetExactPart(targetPsd3);
				if (targetPart3 != null && isCopying(targetPart3))
				{
					if (WeaponSelfTargets == null)
					{
						WeaponSelfTargets = new Dictionary<ID<PartComponentRules>, PartSaveData>();
					}
					WeaponSelfTargets[id5] = GetRulesRelativeSaveData(targetPsd3, new PartSaveData(part), ship.Rules);
				}
			}
			if (ship.Metadata.WeaponDirectControlBindings.TryGetValue(key5, out var binding))
			{
				if (WeaponDirectControlBindings == null)
				{
					WeaponDirectControlBindings = new Dictionary<ID<PartComponentRules>, int?>();
				}
				WeaponDirectControlBindings[id5] = binding;
			}
			if (weaponRules.CanEditCustomCoverage)
			{
				if (CustomWeaponCoverages == null)
				{
					CustomWeaponCoverages = new Dictionary<ID<PartComponentRules>, WeaponCoverage>();
				}
				if (ship.Metadata.CustomWeaponCoverages.TryGetValue(key5, out var coverage))
				{
					CustomWeaponCoverages[id5] = coverage.Confirmed;
				}
				else
				{
					CustomWeaponCoverages[id5] = default;
				}
			}
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public PartMetadata Clone()
	{
		PartMetadata ret = new PartMetadata();
		if (ControlGroups != null)
		{
			ret.ControlGroups = new HashSet<int>(ControlGroups);
		}
		if (UIToggles != null)
		{
			ret.UIToggles = new Dictionary<ID<PartToggleGuiRules>, int>(UIToggles);
		}
		if (UIColors != null)
		{
			ret.UIColors = new Dictionary<ID<PartColorGuiRules>, Color>(UIColors);
		}
		ret.CrewSourceRole = CrewSourceRole;
		if (CrewSourceTargets != null)
		{
			ret.CrewSourceTargets = new HashSet<PartSaveData>(CrewSourceTargets);
		}
		if (ResourceSupplierTargets != null)
		{
			ret.ResourceSupplierTargets = new HashSet<PartSaveData>(ResourceSupplierTargets);
		}
		if (FlexResourceGridTypes != null)
		{
			ret.FlexResourceGridTypes = new Dictionary<IntVector2, ID<ResourceRules>>(FlexResourceGridTypes);
		}
		if (ResourceConsumptionToggles != null)
		{
			ret.ResourceConsumptionToggles = new Dictionary<ID<PartComponentRules>, bool>(ResourceConsumptionToggles);
		}
		if (ResourceSupplyToggles != null)
		{
			ret.ResourceSupplyToggles = new Dictionary<ID<PartComponentRules>, bool>(ResourceSupplyToggles);
		}
		if (WeaponSelfTargets != null)
		{
			ret.WeaponSelfTargets = new Dictionary<ID<PartComponentRules>, PartSaveData>(WeaponSelfTargets);
		}
		if (WeaponDirectControlBindings != null)
		{
			ret.WeaponDirectControlBindings = new Dictionary<ID<PartComponentRules>, int?>(WeaponDirectControlBindings);
		}
		if (CustomWeaponCoverages != null)
		{
			ret.CustomWeaponCoverages = new Dictionary<ID<PartComponentRules>, WeaponCoverage>(CustomWeaponCoverages);
		}
		return ret;
	}

	/// <summary>
	/// Applies this metadata to the specified part.
	/// </summary>
	public void ApplyPreShipUpdate(Ship ship, PartSaveData psd, bool applyToBlueprints)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ship.Metadata.SetPartControlGroups(psd, ControlGroups);
		Dictionary<ID<PartToggleGuiRules>, int> uIToggles = UIToggles;
		if (uIToggles != null && uIToggles.Count > 0)
		{
			foreach (var (id, mode) in UIToggles)
			{
				GameRoot? game = ship.Game;
				if (game != null && game.Mode.IsToggleChoiceLocked(ship.Rules.PartsByID[psd.ID], id, mode, ship))
				{
					continue;
				}
				ship.Metadata.PartUIToggleStates.Set((psd, id), mode, applyToBlueprints);
				ship.BlueprintParts.GetExactPart(psd)?.OnPartUIToggleStatesChanged();
				if (applyToBlueprints)
				{
					continue;
				}
				Part part = ship.Parts.GetExactPart(psd);
				if (part != null)
				{
					PartUIToggle toggle = PartUIToggle.GetOnPart(part, id);
					if (toggle != null)
					{
						toggle.Mode = mode;
					}
				}
			}
		}
		Dictionary<ID<PartColorGuiRules>, Color> uIColors = UIColors;
		if (uIColors != null && uIColors.Count > 0)
		{
			foreach (var (id2, color2) in UIColors)
			{
				ship.Metadata.PartUIColorValues.Set((psd, id2), color2, applyToBlueprints);
				if (applyToBlueprints)
				{
					continue;
				}
				Part part2 = ship.Parts.GetExactPart(psd);
				if (part2 != null)
				{
					PartUIColor uiColor = PartUIColor.GetOnPart(part2, id2);
					if (uiColor != null)
					{
						uiColor.Color = color2;
					}
				}
			}
		}
		ResourcesUpdateInfo rui = null;
		Dictionary<IntVector2, ID<ResourceRules>> flexResourceGridTypes = FlexResourceGridTypes;
		if (flexResourceGridTypes != null && flexResourceGridTypes.Count > 0)
		{
			if (rui == null)
			{
				rui = ResourcesUpdateInfo.Alloc(ship);
			}
			foreach (var (rulesCell, resourceType) in FlexResourceGridTypes)
			{
				IntVector2 shipCell = ship.Rules.PartsByID[psd.ID].GetShipRelativeCell(rulesCell, PartSaveData.GetPartLocation(ship.Rules, psd), psd.Rotation, psd.FlipX);
				ID<ResourceRules>? existingType = ship.Metadata.GetFlexResourceGridType(shipCell);
				rui.TileTypeChanges.Add(new ResourceTileTypeChange(shipCell, existingType, resourceType));
			}
		}
		ID<PartComponentRules> key;
		bool value;
		if (ResourceConsumptionToggles != null)
		{
			if (rui == null)
			{
				rui = ResourcesUpdateInfo.Alloc(ship);
			}
			foreach (KeyValuePair<ID<PartComponentRules>, bool> resourceConsumptionToggle in ResourceConsumptionToggles)
			{
				resourceConsumptionToggle.Deconstruct(out key, out value);
				ID<PartComponentRules> id3 = key;
				bool on = value;
				bool curOn = ship.Metadata.ResourceConsumptionToggles.GetValueOrDefault((psd, id3), defaultValue: true);
				if (curOn != on)
				{
					rui.ConsumptionToggleChanges.Add(new ResourceToggleChange(new PartInfo(psd, ship.Rules), id3, on));
				}
			}
		}
		if (ResourceSupplyToggles != null)
		{
			if (rui == null)
			{
				rui = ResourcesUpdateInfo.Alloc(ship);
			}
			foreach (KeyValuePair<ID<PartComponentRules>, bool> resourceSupplyToggle in ResourceSupplyToggles)
			{
				resourceSupplyToggle.Deconstruct(out key, out value);
				ID<PartComponentRules> id4 = key;
				bool on2 = value;
				bool curOn2 = ship.Metadata.ResourceSupplyToggles.GetValueOrDefault((psd, id4), defaultValue: true);
				if (curOn2 != on2)
				{
					rui.SupplyToggleChanges.Add(new ResourceToggleChange(new PartInfo(psd, ship.Rules), id4, on2));
				}
			}
		}
		if (rui != null && rui.CanApply())
		{
			ship.ResourcesHistory.RegisterUpdate(rui);
			rui.Apply();
			rui.Release();
		}
		if (WeaponSelfTargets != null)
		{
			foreach (KeyValuePair<ID<PartComponentRules>, PartSaveData> weaponSelfTarget in WeaponSelfTargets)
			{
				weaponSelfTarget.Deconstruct(out key, out var value2);
				ID<PartComponentRules> id5 = key;
				PartSaveData targetRulesPsd = value2;
				PartSaveData targetPsd = GetShipRelativeSaveData(targetRulesPsd, psd, ship.Rules);
				ship.Metadata.WeaponSelfTargets[(psd, id5)] = targetPsd;
				Part weaponPart = ship.Parts.GetExactPart(psd);
				Part targetPart = ship.Parts.GetExactPart(targetPsd);
				if (weaponPart != null && targetPart != null && weaponPart.TryGetComponent<Weapon>(id5, out Weapon weapon) && weapon.Rules.ShouldSaveSelfTargetPartCategories(targetPart))
				{
					WeaponTarget wt = new WeaponTarget(weapon, targetPart, new CommandID(null, int.MaxValue), true);
					weapon.ExplicitTargets.EnqueueTarget(wt, append: false, confirmed: true, refreshSelfTargetMetadata: false);
				}
			}
		}
		if (WeaponDirectControlBindings != null)
		{
			foreach (KeyValuePair<ID<PartComponentRules>, int?> weaponDirectControlBinding in WeaponDirectControlBindings)
			{
				weaponDirectControlBinding.Deconstruct(out key, out var value3);
				ID<PartComponentRules> id6 = key;
				int? binding = value3;
				ship.Metadata.WeaponDirectControlBindings[(psd, id6)] = binding;
				Part weaponPart2 = ship.Parts.GetExactPart(psd);
				if (weaponPart2 != null && weaponPart2.TryGetComponent<Weapon>(id6, out Weapon weapon2) && weapon2.Rules.AllowDirectControl)
				{
					weapon2.DirectControlBinding = binding;
				}
			}
		}
		if (CustomWeaponCoverages == null)
		{
			return;
		}
		foreach (KeyValuePair<ID<PartComponentRules>, WeaponCoverage> customWeaponCoverage in CustomWeaponCoverages)
		{
			customWeaponCoverage.Deconstruct(out key, out var value4);
			ID<PartComponentRules> id7 = key;
			WeaponCoverage coverage = value4;
			value4 = default;
			if (coverage == value4)
			{
				ship.Metadata.CustomWeaponCoverages.Remove((psd, id7));
			}
			else
			{
				ship.Metadata.CustomWeaponCoverages[(psd, id7)] = new MPValue<WeaponCoverage>(coverage);
			}
		}
	}

	/// <summary>
	/// Applies this metadata to the specified part.
	/// </summary>
	public void ApplyPostShipUpdate(Ship ship, PartSaveData psd)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		RoleUpdateInfo rui = null;
		(int, string)? crewSourceRole = CrewSourceRole;
		if (crewSourceRole.HasValue)
		{
			(int, string) roleInfo = crewSourceRole.GetValueOrDefault();
			if (!ship.Metadata.CrewSourceRoles.TryGetValue(psd, out var curRoleID))
			{
				curRoleID = ship.Roles.DefaultRole.ID;
			}
			string roleName = roleInfo.Item2;
			int newRoleID = ((roleName == null) ? (ship.Roles.GetRoleByID(roleInfo.Item1)?.ID ?? ship.Roles.DefaultRole.ID) : (ship.Roles.GetRoleByName(roleName, roleInfo.Item1)?.ID ?? ship.Roles.DefaultRole.ID));
			if (curRoleID != newRoleID)
			{
				if (rui == null)
				{
					rui = RoleUpdateInfo.Alloc(ship);
				}
				rui.SourceRoleChanges.Add(new SourceRoleChange(new PartInfo(psd, ship.Rules), curRoleID, newRoleID));
			}
		}
		if (CrewSourceTargets != null)
		{
			foreach (PartSaveData targetPsd in CrewSourceTargets)
			{
				PartSaveData relativePsd = GetShipRelativeSaveData(targetPsd, psd, ship.Rules);
				if (!ship.Metadata.CrewSourceTargets.Contains(psd, relativePsd))
				{
					if (rui == null)
					{
						rui = RoleUpdateInfo.Alloc(ship);
					}
					rui.SourceTargetAdds.Add(new SourceTargetChange(new PartInfo(psd, ship.Rules), new PartInfo(relativePsd, ship.Rules)));
				}
			}
		}
		if (rui != null && rui.CanApply())
		{
			ship.RoleHistory.RegisterUpdate(rui);
			rui.Apply();
			rui.Release();
		}
		ResourcesUpdateInfo rui2 = null;
		if (ResourceSupplierTargets != null)
		{
			foreach (PartSaveData targetPsd2 in ResourceSupplierTargets)
			{
				PartSaveData relativePsd2 = GetShipRelativeSaveData(targetPsd2, psd, ship.Rules);
				if (!ship.Metadata.ResourceSupplierTargets.Contains(psd, relativePsd2))
				{
					if (rui2 == null)
					{
						rui2 = ResourcesUpdateInfo.Alloc(ship);
					}
					rui2.SupplierTargetAdds.Add(new SupplierTargetChange(new PartInfo(psd, ship.Rules), new PartInfo(relativePsd2, ship.Rules)));
				}
			}
		}
		if (rui2 != null && rui2.CanApply())
		{
			ship.ResourcesHistory.RegisterUpdate(rui2);
			rui2.Apply();
			rui2.Release();
		}
	}

	/// <summary>
	/// Rotates the metadata the specified number of 90-degree rotations.
	/// </summary>
	public void Rotate(int rotations, PartInfo relativeToUnrotated, PartInfo relativeToRotated, ShipRules shipRules, IntRect shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		PartSaveData relToUnrotatedPsd = new PartSaveData(relativeToUnrotated);
		PartSaveData relToRotatedPsd = new PartSaveData(relativeToRotated);
		IntVector2 intCenter = shipBounds.IntCenter;
		Transform(_RotatePart, _RotateCell, (Arc arc) => arc.Rotate((float)rotations * (float)Angle.Ninety), (float restPosition) => restPosition);
		IntVector2 _RotateCell(IntVector2 cell)
		{
			IntVector2 shipCell = relativeToUnrotated.Rules.GetShipRelativeCell(cell, relativeToUnrotated.Location, relativeToUnrotated.Rotation, relativeToUnrotated.FlipX).Rotate90Around(in intCenter, rotations);
			return relativeToRotated.Rules.GetRulesRelativeCell(shipCell, relativeToRotated.Location, relativeToRotated.Rotation, relativeToRotated.FlipX);
		}
		PartSaveData _RotatePart(PartSaveData psd)
		{
			PartSaveData shipRel = GetShipRelativeSaveData(psd, relToUnrotatedPsd, shipRules);
			PartInfo pi = new PartInfo(shipRel, shipRules).RotateAround(intCenter, rotations);
			shipRel = new PartSaveData(pi);
			return GetRulesRelativeSaveData(shipRel, relToRotatedPsd, shipRules);
		}
	}

	/// <summary>
	/// Flips the metadata horizontally relative to the specified part.
	/// </summary>
	public void FlipX(PartInfo relativeToUnflipped, PartInfo relativeToFlipped, ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		PartSaveData relToUnflippedPsd = new PartSaveData(relativeToUnflipped);
		PartSaveData relToFlippedPsd = new PartSaveData(relativeToFlipped);
		Transform(_FlipPart, _FlipCell, (Arc arc) => new Arc((Direction)(0f - (float)arc.FarEdge), arc.Width), (float restPosition) => 1f - restPosition);
		IntVector2 _FlipCell(IntVector2 cell)
		{
			IntVector2 shipCell = relativeToUnflipped.Rules.GetShipRelativeCell(cell, relativeToUnflipped.Location, relativeToUnflipped.Rotation, relativeToUnflipped.FlipX);
			shipCell = Ship.MirrorCellX(shipCell, shipBounds);
			return relativeToFlipped.Rules.GetRulesRelativeCell(shipCell, relativeToFlipped.Location, relativeToFlipped.Rotation, relativeToFlipped.FlipX);
		}
		PartSaveData _FlipPart(PartSaveData psd)
		{
			PartSaveData shipRel = GetShipRelativeSaveData(psd, relToUnflippedPsd, shipRules);
			PartInfo pi = new PartInfo(shipRel, shipRules).MirrorX(shipBounds);
			shipRel = new PartSaveData(pi);
			return GetRulesRelativeSaveData(shipRel, relToFlippedPsd, shipRules);
		}
	}

	/// <summary>
	/// Flips the metadata vertically relative to the specified part.
	/// </summary>
	public void FlipY(PartInfo relativeToUnflipped, PartInfo relativeToFlipped, ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		PartSaveData relToUnflippedPsd = new PartSaveData(relativeToUnflipped);
		PartSaveData relToFlippedPsd = new PartSaveData(relativeToFlipped);
		Transform(_FlipPart, _FlipCell, (Arc arc) => new Arc((Direction)(0f - (float)arc.FarEdge), arc.Width), (float restPosition) => 1f - restPosition);
		IntVector2 _FlipCell(IntVector2 cell)
		{
			IntVector2 shipCell = relativeToUnflipped.Rules.GetShipRelativeCell(cell, relativeToUnflipped.Location, relativeToUnflipped.Rotation, relativeToUnflipped.FlipX);
			shipCell = Ship.MirrorCellY(shipCell, shipBounds);
			return relativeToFlipped.Rules.GetRulesRelativeCell(shipCell, relativeToFlipped.Location, relativeToFlipped.Rotation, relativeToFlipped.FlipX);
		}
		PartSaveData _FlipPart(PartSaveData psd)
		{
			PartSaveData shipRel = GetShipRelativeSaveData(psd, relToUnflippedPsd, shipRules);
			PartInfo pi = new PartInfo(shipRel, shipRules).MirrorY(shipBounds);
			shipRel = new PartSaveData(pi);
			return GetRulesRelativeSaveData(shipRel, relToFlippedPsd, shipRules);
		}
	}

	/// <summary>
	/// Flips the metadata diagonally NE/SW relative to the specified part.
	/// </summary>
	public void FlipNESW(PartInfo relativeToUnflipped, PartInfo relativeToFlipped, ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		PartSaveData relToUnflippedPsd = new PartSaveData(relativeToUnflipped);
		PartSaveData relToFlippedPsd = new PartSaveData(relativeToFlipped);
		Transform(_FlipPart, _FlipCell, (Arc arc) => new Arc((Direction)(0f - (float)arc.FarEdge), arc.Width), (float restPosition) => 1f - restPosition);
		IntVector2 _FlipCell(IntVector2 cell)
		{
			IntVector2 shipCell = relativeToUnflipped.Rules.GetShipRelativeCell(cell, relativeToUnflipped.Location, relativeToUnflipped.Rotation, relativeToUnflipped.FlipX);
			shipCell = Ship.MirrorCellNESW(shipCell, shipBounds);
			return relativeToFlipped.Rules.GetRulesRelativeCell(shipCell, relativeToFlipped.Location, relativeToFlipped.Rotation, relativeToFlipped.FlipX);
		}
		PartSaveData _FlipPart(PartSaveData psd)
		{
			PartSaveData shipRel = GetShipRelativeSaveData(psd, relToUnflippedPsd, shipRules);
			PartInfo pi = new PartInfo(shipRel, shipRules).MirrorNESW(shipBounds);
			shipRel = new PartSaveData(pi);
			return GetRulesRelativeSaveData(shipRel, relToFlippedPsd, shipRules);
		}
	}

	/// <summary>
	/// Flips the metadata diagonally NW/SE relative to the specified part.
	/// </summary>
	public void FlipNWSE(PartInfo relativeToUnflipped, PartInfo relativeToFlipped, ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		PartSaveData relToUnflippedPsd = new PartSaveData(relativeToUnflipped);
		PartSaveData relToFlippedPsd = new PartSaveData(relativeToFlipped);
		Transform(_FlipPart, _FlipCell, (Arc arc) => new Arc((Direction)(0f - (float)arc.FarEdge), arc.Width), (float restPosition) => 1f - restPosition);
		IntVector2 _FlipCell(IntVector2 cell)
		{
			IntVector2 shipCell = relativeToUnflipped.Rules.GetShipRelativeCell(cell, relativeToUnflipped.Location, relativeToUnflipped.Rotation, relativeToUnflipped.FlipX);
			shipCell = Ship.MirrorCellNWSE(shipCell, shipBounds);
			return relativeToFlipped.Rules.GetRulesRelativeCell(shipCell, relativeToFlipped.Location, relativeToFlipped.Rotation, relativeToFlipped.FlipX);
		}
		PartSaveData _FlipPart(PartSaveData psd)
		{
			PartSaveData shipRel = GetShipRelativeSaveData(psd, relToUnflippedPsd, shipRules);
			PartInfo pi = new PartInfo(shipRel, shipRules).MirrorNWSE(shipBounds);
			shipRel = new PartSaveData(pi);
			return GetRulesRelativeSaveData(shipRel, relToFlippedPsd, shipRules);
		}
	}

	/// <summary>
	/// Transforms all of the metadata using the specified functions.
	/// </summary>
	private void Transform(Func<PartSaveData, PartSaveData> transformPart, Func<IntVector2, IntVector2> transformCell, Func<Arc, Arc> transformArc, Func<float, float> transformRestPosition)
	{
		if (CrewSourceTargets != null)
		{
			HashSet<PartSaveData> newCrewSourceTargets = new HashSet<PartSaveData>();
			foreach (PartSaveData psd in CrewSourceTargets)
			{
				newCrewSourceTargets.Add(transformPart(psd));
			}
			CrewSourceTargets = newCrewSourceTargets;
		}
		if (ResourceSupplierTargets != null)
		{
			HashSet<PartSaveData> newResourceSupplierTargets = new HashSet<PartSaveData>();
			foreach (PartSaveData psd2 in ResourceSupplierTargets)
			{
				newResourceSupplierTargets.Add(transformPart(psd2));
			}
			ResourceSupplierTargets = newResourceSupplierTargets;
		}
		if (FlexResourceGridTypes != null)
		{
			Dictionary<IntVector2, ID<ResourceRules>> newFlexResourceGridTypes = new Dictionary<IntVector2, ID<ResourceRules>>();
			foreach (var (rulesCell, resourceType) in FlexResourceGridTypes)
			{
				newFlexResourceGridTypes.Add(transformCell(rulesCell), resourceType);
			}
			FlexResourceGridTypes = newFlexResourceGridTypes;
		}
		ID<PartComponentRules> key;
		if (WeaponSelfTargets != null)
		{
			Dictionary<ID<PartComponentRules>, PartSaveData> newWeaponSelfTargets = new Dictionary<ID<PartComponentRules>, PartSaveData>();
			foreach (KeyValuePair<ID<PartComponentRules>, PartSaveData> weaponSelfTarget in WeaponSelfTargets)
			{
				weaponSelfTarget.Deconstruct(out key, out var value);
				ID<PartComponentRules> id = key;
				PartSaveData psd3 = value;
				newWeaponSelfTargets.Add(id, transformPart(psd3));
			}
			WeaponSelfTargets = newWeaponSelfTargets;
		}
		if (CustomWeaponCoverages == null)
		{
			return;
		}
		Dictionary<ID<PartComponentRules>, WeaponCoverage> newCustomWeaponCoverages = new Dictionary<ID<PartComponentRules>, WeaponCoverage>();
		foreach (KeyValuePair<ID<PartComponentRules>, WeaponCoverage> customWeaponCoverage in CustomWeaponCoverages)
		{
			customWeaponCoverage.Deconstruct(out key, out var value2);
			ID<PartComponentRules> id2 = key;
			WeaponCoverage coverage = value2;
			float? range = coverage.Range;
			Arc? arc = coverage.Arc;
			Arc? arc3;
			if (arc.HasValue)
			{
				Arc arc2 = arc.GetValueOrDefault();
				arc3 = transformArc(arc2);
			}
			else
			{
				arc3 = null;
			}
			float? restPosition = coverage.RestPosition;
			float? restPosition3;
			if (restPosition.HasValue)
			{
				float restPosition2 = restPosition.GetValueOrDefault();
				restPosition3 = transformRestPosition(restPosition2);
			}
			else
			{
				restPosition3 = null;
			}
			newCustomWeaponCoverages.Add(id2, new WeaponCoverage(range, arc3, restPosition3));
		}
		CustomWeaponCoverages = newCustomWeaponCoverages;
	}

	/// <summary>
	/// Transforms the specified PartSaveData into rules space relative to the specified part.
	/// </summary>
	private static PartSaveData GetRulesRelativeSaveData(PartSaveData psd, PartSaveData relativeTo, ShipRules shipRules)
	{
		PartRules rules = shipRules.PartsByID[psd.ID];
		IntRect rect = PartSaveData.GetPartRect(shipRules, psd);
		int rot = (rules.IsRotateable ? Mathx.Wrap(psd.Rotation - relativeTo.Rotation, 4) : 0);
		bool flipX = psd.FlipX;
		if (relativeTo.FlipX)
		{
			if (rules.IsFlippable)
			{
				flipX = !flipX;
			}
			if (rules.IsRotateable)
			{
				switch (rot)
				{
				case 1:
					rot = 3;
					break;
				case 3:
					rot = 1;
					break;
				}
			}
		}
		IntVector2 cell = shipRules.PartsByID[relativeTo.ID].GetRulesRelativeRect(rect, PartSaveData.GetPartLocation(shipRules, relativeTo), relativeTo.Rotation, relativeTo.FlipX).Location + shipRules.PartsByID[psd.ID].GetSaveLocationOffset(rot, flipX);
		return new PartSaveData(psd.ID, cell, rot, flipX);
	}

	/// <summary>
	/// Un-transforms the specified rules-relative PartSaveData into ship-relative coordinates.
	/// </summary>
	private static PartSaveData GetShipRelativeSaveData(PartSaveData psd, PartSaveData relativeTo, ShipRules shipRules)
	{
		PartRules rules = shipRules.PartsByID[psd.ID];
		int rot = psd.Rotation;
		bool flipX = psd.FlipX;
		if (relativeTo.FlipX)
		{
			if (rules.IsFlippable)
			{
				flipX = !flipX;
			}
			if (rules.IsRotateable)
			{
				switch (rot)
				{
				case 1:
					rot = 3;
					break;
				case 3:
					rot = 1;
					break;
				}
			}
		}
		IntRect rect = PartSaveData.GetPartRect(shipRules, psd);
		rot = (rules.IsRotateable ? Mathx.Wrap(rot + relativeTo.Rotation, 4) : 0);
		IntVector2 cell = shipRules.PartsByID[relativeTo.ID].GetShipRelativeRect(rect, PartSaveData.GetPartLocation(shipRules, relativeTo), relativeTo.Rotation, relativeTo.FlipX).Location + shipRules.PartsByID[psd.ID].GetSaveLocationOffset(rot, flipX);
		return new PartSaveData(psd.ID, cell, rot, flipX);
	}
}
