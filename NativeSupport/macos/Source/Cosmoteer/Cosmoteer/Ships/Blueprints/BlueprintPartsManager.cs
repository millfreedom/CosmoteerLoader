using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Game.Gui.Build.Stats;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Ftl;
using Cosmoteer.Ships.Repairs;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Stores and manages all of the blueprint parts for a single ship.
/// </summary>
internal class BlueprintPartsManager : CommonBasePartsManager<BlueprintPart>
{
	/// <summary>
	/// Contains methods of BlueprintPart that should only be called by BlueprintPartsManager.
	/// </summary>
	public interface IBlueprintPartMethods
	{
		/// <summary>
		/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to update the IsValid and InvalidReasons properties.
		/// Assumes that the ship's blueprint contiguity has already been updated.
		/// </summary>
		void UpdateValidity(Ship ship);

		/// <summary>
		/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to remove all InvalidReasons.
		/// </summary>
		void ClearInvalidReasons();
	}

	/// <summary>
	/// Implements IDisposable such that when Dispose() is called it disable temporary validity check mode.
	/// </summary>
	public readonly struct TempValidityCheckEnder(BlueprintPartsManager bpm) : IDisposable
	{
		/// <summary>
		/// Disables temporary validity check suppression.
		/// </summary>
		public void Dispose()
		{
			bpm.IsDoingTempValidityCheckUpdate = false;
			bpm.GetToggleModeOverride = null;
			bpm.Ship.SetNeedsBlueprintValidityUpdate();
		}
	}

	private static readonly InvalidReasons[] INVALID_REASONS = (InvalidReasons[])Enum.GetValues(typeof(InvalidReasons));

	private readonly HashSet<BlueprintPart> _partsNeedingValidityUpdate = new HashSet<BlueprintPart>();

	private readonly Dictionary<InvalidReasons, int> _invalidReasonCounts = new Dictionary<InvalidReasons, int>();

	private readonly HashSet<BlueprintPart> _invalidParts = new HashSet<BlueprintPart>();

	private readonly HashSet<BlueprintPart> _unmatchedParts = new HashSet<BlueprintPart>();

	private readonly Dictionary<BuffType, BuffManager> _buffManagers = new Dictionary<BuffType, BuffManager>();

	private readonly Dictionary<(ID<PartStatRules> ID, int Index), float> _statTotals = new Dictionary<(ID<PartStatRules>, int), float>();

	private int _unconditionalResourceCosts;

	private readonly Dictionary<BlueprintPart, ConditionalResourceCost> _conditionalResourceCosts = new Dictionary<BlueprintPart, ConditionalResourceCost>();

	/// <summary>
	/// This property will be set after calling UpdateValidity.
	/// It tells whether the blueprints are currently valid.
	/// </summary>
	public bool IsValid => InvalidReasons == InvalidReasons.None;

	/// <summary>
	/// This property will be set after calling UpdateValidity.
	/// It gives the specific reasons, if any, why the ship is invalid.
	/// </summary>
	public InvalidReasons InvalidReasons { get; private set; }

	/// <summary>
	/// Gets all of the blueprint parts that are currently invalid due to part placement rules.
	/// </summary>
	public IReadOnlySet<BlueprintPart> InvalidParts => _invalidParts;

	/// <summary>
	/// Gets all of the blueprint parts that do not have matching physical parts.
	/// </summary>
	public IReadOnlySet<BlueprintPart> UnmatchedParts => _unmatchedParts;

	/// <summary>
	/// Gets whether the ship's blueprints and physical parts are of an identical configuration.
	/// </summary>
	public bool MatchesPhysical
	{
		get
		{
			if (_unmatchedParts.Count == 0)
			{
				return Ship.Parts.UnmatchedParts.Count == 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether a temporary validity check is being performed and any operations not necessary for validity checking should be suppressed.
	/// </summary>
	public bool IsDoingTempValidityCheckUpdate { get; private set; }

	public Func<Ship, PartInfo, ID<PartToggleGuiRules>, int>? GetToggleModeOverride { get; private set; }

	/// <summary>
	/// Creates a new blueprint parts manager component.
	/// </summary>
	public BlueprintPartsManager(Ship ship)
		: base(ship)
	{
		ship.ComponentsCreated += OnShipComponentsCreated;
		PartAdded += OnBlueprintPartAdded;
		PartRemoving += OnBlueprintPartRemoving;
	}

	/// <summary>
	/// Loads the specified PartSaveData array as new blueprint parts.
	/// </summary>
	public void LoadSaveData(PartSaveData[] saveData, IntVector2 offset = default(IntVector2))
	{
		if (saveData == null)
		{
			throw new ArgumentNullException("saveData");
		}
		Ship.BlueprintPartNetworks.BeginBatchOperation();
		for (int i = 0; i < saveData.Length; i++)
		{
			PartSaveData psd = saveData[i];
			if (!Ship.Rules.PartsByID.TryGetValue(psd.ID, out PartRules rules))
			{
				continue;
			}
			int rot = (rules.IsRotateable ? psd.Rotation : 0);
			bool flipX = rules.IsFlippable && (psd.FlipX || (rules.FlipWhenLoadingIDs?.Contains(psd.ID) ?? false));
			IntVector2 loc = psd.Location + offset - rules.GetSaveLocationOffset(rot, flipX);
			IntRect rect = rules.GetRect(loc, rot);
			if (HasPartAt(rect))
			{
				continue;
			}
			if (rules.NotInDemo && rules.CreatePartPerTileWhenGrabbed != default(ID<PartRules>))
			{
				IntRect physicalRect = rules.GetPhysicalRect(loc, rot, flipX);
				PartRules perTileRules = Ship.Rules.PartsByID[rules.CreatePartPerTileWhenGrabbed];
				foreach (IntVector2 cell in physicalRect)
				{
					CreateBlueprintPart(perTileRules, cell, 0, flipX: false);
				}
			}
			else
			{
				CreateBlueprintPart(rules, loc, rot, flipX);
			}
		}
		Ship.BlueprintPartNetworks.EndBatchOperation();
	}

	/// <summary>
	/// Writes the current state of the ship's blueprint parts to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("BlueprintParts", GetSaveData());
	}

	/// <summary>
	/// Reads the current state of the ship's blueprint parts from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		PartSaveData[] parts = reader.ReadFromPath<PartSaveData[]>("BlueprintParts");
		LoadSaveData(parts);
	}

	/// <summary>
	/// Creates and adds a new blueprint part at the specified location and rotation.
	/// </summary>
	public BlueprintPart CreateBlueprintPart(PartRules rules, IntVector2 loc, int rot, bool flipX)
	{
		BlueprintPart part = new BlueprintPart(rules, loc, rot, flipX, IsDoingTempValidityCheckUpdate);
		AddBlueprintPart(part);
		return part;
	}

	/// <summary>
	/// Adds the specified blueprint part to the ship at the specified location and rotation.
	/// </summary>
	public void AddBlueprintPart(BlueprintPart part)
	{
		AddPart(part, () =>
		{
			((IBlueprintPartMethods)part).ClearInvalidReasons();
			_partsNeedingValidityUpdate.Add(part);
			foreach (var prohibitedCell in part.GetProhibitedCells())
			{
				IntVector2 item = prohibitedCell.Cell;
				BlueprintPart blueprintPart = base[item];
				if (blueprintPart != null)
				{
					_partsNeedingValidityUpdate.Add(blueprintPart);
				}
			}
			if (part.Rules.AffectsValidityOfCategories != null)
			{
				foreach (ID<PartCategory> current in part.Rules.AffectsValidityOfCategories)
				{
					_partsNeedingValidityUpdate.AddRange(GetPartsInCategory(current));
				}
			}
			if (!IsDoingTempValidityCheckUpdate)
			{
				BlueprintRenderer optionalBlueprintRenderer = Ship.OptionalBlueprintRenderer;
				if (optionalBlueprintRenderer != null)
				{
					IntRect a = part.Rect;
					IntRect physicalRect = part.PhysicalRect;
					if (a != physicalRect)
					{
						foreach (IntVector2 current2 in a.Where((IntVector2 c) => !physicalRect.Contains(in c)))
						{
							optionalBlueprintRenderer.AddProhibitedCell(default, current2);
						}
					}
					if (Sim != null)
					{
						part.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode, refreshDoors: true);
					}
				}
				_statTotals.Clear();
			}
		});
		part.Rules.GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost conditionalCost);
		_unconditionalResourceCosts += unconditionalCost;
		if (conditionalCost != null)
		{
			_conditionalResourceCosts.Add(part, conditionalCost);
		}
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Removes the specified blueprint part from the ship.
	/// </summary>
	/// <param name="removeDoors">If true, doors adjacent to the part will be removed.</param>
	public void RemoveBlueprintPart(BlueprintPart part, bool removeDoors)
	{
		if (removeDoors)
		{
			foreach (BlueprintDoor bd in part.GetBlueprintDoors())
			{
				Ship.BlueprintDoors.RemoveBlueprintDoor(bd);
			}
		}
		RemovePart(part, (PartReplacementInfo?)null, () =>
		{
			SubtractInvalidReasons(part.InvalidReasons);
			_invalidParts.Remove(part);
			_partsNeedingValidityUpdate.Remove(part);
			foreach (var prohibitedCell in part.GetProhibitedCells())
			{
				IntVector2 item = prohibitedCell.Cell;
				BlueprintPart blueprintPart = base[item];
				if (blueprintPart != null)
				{
					_partsNeedingValidityUpdate.Add(blueprintPart);
				}
			}
			if (part.Rules.AffectsValidityOfCategories != null)
			{
				foreach (ID<PartCategory> current in part.Rules.AffectsValidityOfCategories)
				{
					_partsNeedingValidityUpdate.AddRange(GetPartsInCategory(current));
				}
			}
			if (!IsDoingTempValidityCheckUpdate)
			{
				BlueprintRenderer optionalBlueprintRenderer = Ship.OptionalBlueprintRenderer;
				if (optionalBlueprintRenderer != null)
				{
					IntRect a = part.Rect;
					IntRect physicalRect = part.PhysicalRect;
					if (a != physicalRect)
					{
						foreach (IntVector2 current2 in a.Where((IntVector2 c) => !physicalRect.Contains(in c)))
						{
							optionalBlueprintRenderer.RemoveProhibitedCell(default, current2);
						}
					}
				}
				_statTotals.Clear();
			}
		});
		part.Rules.GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost conditionalCost);
		_unconditionalResourceCosts -= unconditionalCost;
		if (conditionalCost != null)
		{
			_conditionalResourceCosts.Remove(part);
		}
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Removes all blueprint parts from the ship.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			RemoveBlueprintPart(base[0], removeDoors: true);
		}
	}

	/// <summary>
	/// Updates the IsValid property of each blueprint part depending on whether that part is currently valid for the blueprints.
	/// </summary>
	/// <returns>True if all blueprint parts are valid, otherwise false.</returns>
	public bool UpdateValidity()
	{
		Ship.BlueprintContiguity.UpdateContiguity();
		foreach (BlueprintPart blueprintPart in _partsNeedingValidityUpdate)
		{
			InvalidReasons oldReasons = blueprintPart.InvalidReasons;
			((IBlueprintPartMethods)blueprintPart).UpdateValidity(Ship);
			InvalidReasons newReasons = blueprintPart.InvalidReasons;
			InvalidReasons addedReasons = (oldReasons ^ newReasons) & newReasons;
			AddInvalidReasons(addedReasons);
			InvalidReasons removedReasons = (oldReasons ^ newReasons) & oldReasons;
			SubtractInvalidReasons(removedReasons);
			if (blueprintPart.IsValid)
			{
				_invalidParts.Remove(blueprintPart);
			}
			else
			{
				_invalidParts.Add(blueprintPart);
			}
		}
		_partsNeedingValidityUpdate.Clear();
		InvalidReasons reasons = InvalidReasons.None;
		if (!HasMinimumCategories())
		{
			reasons |= InvalidReasons.MinimumCategoriesNotMet;
		}
		foreach (InvalidReasons r in _invalidReasonCounts.Keys)
		{
			reasons |= r;
		}
		InvalidReasons = reasons;
		return IsValid;
	}

	/// <summary>
	/// Performs a breadth-first passability search up to the specified number of breadth expansions.
	/// </summary>
	/// <param name="allowCell">If not null, will be called for every cell to determine whether that cell should be included in the search.</param>
	public IEnumerable<(IntVector2 Cell, int Distance)> BreadthFirstPassabilitySearch(IntVector2 searchOrigin, int maxBreadthExpansions, Predicate<IntVector2>? allowCell = null, PartRules? overrideOriginType = null)
	{
		return BreadthFirstPassabilitySearch(new IntRect(in searchOrigin, in IntVector2.One), maxBreadthExpansions, allowCell, overrideOriginType);
	}

	/// <summary>
	/// Performs a breadth-first passability search up to the specified number of breadth expansions.
	/// </summary>
	/// <param name="allowCell">If not null, will be called for every cell to determine whether that cell should be included in the search.</param>
	public IEnumerable<(IntVector2 Cell, int Distance)> BreadthFirstPassabilitySearch(IntRect searchOrigin, int maxBreadthExpansions, Predicate<IntVector2>? allowCell = null, PartRules? overrideOriginType = null)
	{
		using TempHashSet<IntVector2> foundCells = TempHashSet<IntVector2>.Alloc();
		using TempQueue<IntVector2> queue1 = TempQueue<IntVector2>.Alloc();
		using TempQueue<IntVector2> queue2 = TempQueue<IntVector2>.Alloc();
		Queue<IntVector2> cellsToProcess = queue1;
		Queue<IntVector2> newCellsToProcess = queue2;
		foreach (IntVector2 originCell in searchOrigin)
		{
			cellsToProcess.Enqueue(originCell);
			foundCells.Add(originCell);
		}
		for (int i = 0; i <= maxBreadthExpansions; i++)
		{
			if (cellsToProcess.Count <= 0)
			{
				break;
			}
			while (cellsToProcess.Count > 0)
			{
				IntVector2 cell = cellsToProcess.Dequeue();
				yield return (Cell: cell, Distance: i);
				foreach (IntVector2 adjCell in GetAdjacentPassableCells(cell, searchOrigin.Contains(in cell) ? overrideOriginType : null))
				{
					if (!foundCells.Contains(adjCell) && (allowCell == null || allowCell(adjCell)))
					{
						foundCells.Add(adjCell);
						newCellsToProcess.Enqueue(adjCell);
					}
				}
			}
			Util.Swap(ref cellsToProcess, ref newCellsToProcess);
		}
	}

	/// <summary>
	/// Returns the fewest number of slots remaining among all of the specified categories.
	/// </summary>
	public int CategorySlotsRemaining(HashSet<ID<PartCategory>> categories)
	{
		if (categories == null)
		{
			throw new ArgumentNullException("categories");
		}
		if (categories.Count > 0)
		{
			return categories.Min((ID<PartCategory> category) => Ship.Rules.GetCategoryMax(category) - CountPartsInCategory(category));
		}
		return int.MaxValue;
	}

	/// <summary>
	/// Returns whether this ship has the minimum number of parts in each category.
	/// </summary>
	public bool HasMinimumCategories()
	{
		return Ship.Rules.CategoryMinimums.All((KeyValuePair<ID<PartCategory>, int> kvp) => GetPartsInCategory(kvp.Key).Count >= kvp.Value);
	}

	/// <summary>
	/// Calculates the jump efficiency of this ship.
	/// </summary>
	public float CalculateJumpEfficiency(List<PendingFtlDrive>? pendingFtlDrives = null, Action<IntVector2, float>? efficiencyPerCell = null)
	{
		IReadOnlyCollection<BlueprintPart> driveParts = GetPartsInCategory(PartCategories.Ftl);
		int pendingCount = pendingFtlDrives?.Count ?? 0;
		if (driveParts.Count == 0 && pendingCount == 0)
		{
			return float.NaN;
		}
		List<Tuple<BlueprintPart, FtlDriveRules, Vector2>> drives = new List<Tuple<BlueprintPart, FtlDriveRules, Vector2>>();
		foreach (BlueprintPart drivePart in driveParts)
		{
			if (pendingCount > 0 && pendingFtlDrives.Any((PendingFtlDrive pendingFtlDrive) => drivePart.Rect.IntersectsWith(pendingFtlDrive.PartRect)))
			{
				continue;
			}
			foreach (FtlDriveRules driveRules in drivePart.Rules.Components.OfType<FtlDriveRules>())
			{
				Vector2 loc = drivePart.TransformPointFromRules(driveRules.GetTotalLocation(drivePart.Rules));
				drives.Add(new Tuple<BlueprintPart, FtlDriveRules, Vector2>(drivePart, driveRules, loc));
			}
		}
		if (drives.Count == 0 && pendingCount == 0)
		{
			return float.NaN;
		}
		float totalMass = 0f;
		float totalEfficiency = 0f;
		using (List<BlueprintPart>.Enumerator enumerator3 = GetEnumerator())
		{
			while (enumerator3.MoveNext())
			{
				BlueprintPart part = enumerator3.Current;
				foreach (IntVector2 item in part.PhysicalRect)
				{
					IntVector2 cell = item;
					Vector2 cellCenter = (Vector2)cell + Vector2.Half;
					float totalCellEfficiency = 0f;
					bool isFtlDrive = false;
					foreach (Tuple<BlueprintPart, FtlDriveRules, Vector2> driveTuple in drives)
					{
						BlueprintPart drivePart2 = driveTuple.Item1;
						if (drivePart2 == part)
						{
							isFtlDrive = true;
						}
						FtlDriveRules driveRules2 = driveTuple.Item2;
						float dist = cellCenter.DistanceTo(driveTuple.Item3);
						totalCellEfficiency += driveRules2.GetJumpEfficiency(dist);
					}
					for (int i = 0; i < pendingCount; i++)
					{
						PendingFtlDrive pending = pendingFtlDrives[i];
						float dist2 = cellCenter.DistanceTo(pending.Location);
						totalCellEfficiency += pending.Rules.GetJumpEfficiency(dist2);
					}
					totalMass += part.Rules.Density;
					totalCellEfficiency = Mathx.Min(totalCellEfficiency, 1f);
					totalEfficiency += totalCellEfficiency * part.Rules.Density;
					if (!isFtlDrive)
					{
						efficiencyPerCell?.Invoke(cell, totalCellEfficiency);
					}
				}
			}
		}
		return totalEfficiency / totalMass;
	}

	/// <summary>
	/// Returns the BuffManager that manages the specified type of buffs on this Ship.
	/// </summary>
	public BuffManager GetBuffManager(BuffType buffType)
	{
		if (buffType == null)
		{
			throw new ArgumentNullException("buffType");
		}
		if (!_buffManagers.TryGetValue(buffType, out BuffManager bm))
		{
			_buffManagers.Add(buffType, bm = new BuffManager(buffType));
		}
		return bm;
	}

	/// <summary>
	/// Should be used in a using statement to create a region in which temporary blueprint updates will be made for the purposes of validity checking.
	/// </summary>
	public TempValidityCheckEnder StartTempValidityCheckUpdate(Func<Ship, PartInfo, ID<PartToggleGuiRules>, int>? getToggleModeOverride = null)
	{
		IsDoingTempValidityCheckUpdate = true;
		GetToggleModeOverride = getToggleModeOverride;
		return new TempValidityCheckEnder(this);
	}

	/// <summary>
	/// Flags the specified part as needing a validity update.
	/// </summary>
	public void FlagForValidityUpdate(BlueprintPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!HasPart(part))
		{
			throw new InvalidOperationException("Can't flag a part for validity checking that is not added to this BlueprintPartsManager.");
		}
		_partsNeedingValidityUpdate.Add(part);
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Flags all parts as needing a validity update.
	/// </summary>
	public void FlagAllForValidityUpdate()
	{
		_partsNeedingValidityUpdate.AddRange(this);
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Returns the total value of the specified stat, via the <paramref name="collectionMode" />.
	/// </summary>
	public float GetStatTotal(StatCollectionMode collectionMode, ID<PartStatRules> statID, int valueIndex = 0)
	{
		return collectionMode switch
		{
			StatCollectionMode.StatBlocks => GetStatTotal(statID, valueIndex), 
			StatCollectionMode.Providers => GetRuntimeStatTotal(statID), 
			StatCollectionMode.ProvidersThenStatBlocks => _GetStatsFromProvidersThenStatBlocks(), 
			_ => throw new ArgumentOutOfRangeException("collectionMode", collectionMode, null), 
		};
		float _GetStatsFromProvidersThenStatBlocks()
		{
			float total = 0f;
			using List<BlueprintPart>.Enumerator enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				BlueprintPart part = enumerator.Current;
				PartStatValues values;
				if (TryGetRuntimeStat(part, statID, out var value))
				{
					total += value;
				}
				else if (part.Rules.Stats != null && part.Rules.Stats.TryGetValue(statID, out values))
				{
					total += values.Values[valueIndex];
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Returns the total value of the specified stat.
	/// </summary>
	public float GetStatTotal(ID<PartStatRules> statID, int valueIndex = 0)
	{
		(ID<PartStatRules>, int) key = (statID, valueIndex);
		if (!_statTotals.TryGetValue(key, out var total))
		{
			using (List<BlueprintPart>.Enumerator enumerator = GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					BlueprintPart part = enumerator.Current;
					if (part.Rules.Stats != null && part.Rules.Stats.TryGetValue(statID, out PartStatValues values))
					{
						total += values.Values[valueIndex];
					}
				}
			}
			_statTotals.Add(key, total);
		}
		return total;
	}

	/// <summary>
	/// Returns the current total value of the specified stat, using <see cref="T:Cosmoteer.Ships.Blueprints.Logic.Values.BlueprintPartStatProvider" /> components.
	/// </summary>
	public float GetRuntimeStatTotal(ID<PartStatRules> statID)
	{
		float total = 0f;
		using List<BlueprintPart>.Enumerator enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			BlueprintPart part = enumerator.Current;
			if (TryGetRuntimeStat(part, statID, out var value))
			{
				total += value;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total maximum value of all resources potentially stored on a ship of this design.
	/// </summary>
	public int GetTotalStoredResourceValue()
	{
		int total = _unconditionalResourceCosts;
		foreach (KeyValuePair<BlueprintPart, ConditionalResourceCost> conditionalResourceCost2 in _conditionalResourceCosts)
		{
			var (part, crc) = conditionalResourceCost2;
			crc(part.Rules, _GetToggleMode, ref total);
			int? _GetToggleMode(ID<PartToggleGuiRules> toggleID)
			{
				return Ship.Metadata.PartUIToggleStates.Get((new PartSaveData(part), toggleID), blueprintMode: true) ?? part.Rules.UIToggleComponentsByID[toggleID].Default;
			}
		}
		foreach (var (cell, resourceType) in Ship.Metadata.FlexResourceGridTypes)
		{
			BlueprintPart bp = base[cell];
			if (bp?.Rules.FlexResourceGridCells != null)
			{
				IntVector2 rulesCell = bp.Rules.GetRulesRelativeCell(cell, bp.Location, bp.Rotation, bp.FlipX);
				if (bp.Rules.FlexResourceGridCells.Contains(rulesCell))
				{
					total += resourceType.GetResourceRules().StackCost;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.PartConstructionQueued += OnPartConstructionQueued;
		cm.PartConstructionUnqueued += OnPartConstructionUnqueued;
		cm.PartDeconstructionQueued += OnPartDeconstructionQueued;
		cm.PartDeconstructionUnqueued += OnPartDeconstructionUnqueued;
	}

	private static bool TryGetRuntimeStat(BlueprintPart part, ID<PartStatRules> statID, out float value)
	{
		value = 0f;
		if (!part.Rules.StatProviderComponentsByStatID.TryGetValue(statID, out PartStatProviderRules providerRules))
		{
			return false;
		}
		BlueprintPartStatProvider provider = part.GetComponent<BlueprintPartStatProvider>(providerRules.ID);
		if (provider.IsActive)
		{
			value = provider.Value;
		}
		return true;
	}

	/// <summary>
	/// Called after the ship's core components have been created.
	/// </summary>
	private void OnShipComponentsCreated(object? sender, EventArgs e)
	{
		Ship.Parts.PartAdded += OnPhysicalPartAdded;
		Ship.Parts.PartRemoved += OnPhysicalPartRemoved;
		Ship.DestroyedParts.PartAdded += OnDestroyedPartAddedOrRemoved;
		Ship.DestroyedParts.PartRemoved += OnDestroyedPartAddedOrRemoved;
	}

	/// <summary>
	/// Called when a physical part is added to the ship.
	/// </summary>
	private void OnPhysicalPartAdded(Part part)
	{
		BlueprintPart matching = GetMatchingPart(part);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
			{
				_unmatchedParts.Remove(matching);
			}
			if (Ship.OptionalBlueprintRenderer != null && Sim != null)
			{
				matching.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode, refreshDoors: true);
			}
		}
	}

	/// <summary>
	/// Called when a physical part is removed from the ship.
	/// </summary>
	private void OnPhysicalPartRemoved(Part part)
	{
		BlueprintPart matching = GetMatchingPart(part);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsConstructionQueued(matching))
			{
				_unmatchedParts.Add(matching);
			}
			if (Ship.OptionalBlueprintRenderer != null && Sim != null)
			{
				matching.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode, refreshDoors: true);
			}
		}
	}

	/// <summary>
	/// Called when a destroyed part is added to or removed from the ship.
	/// </summary>
	private void OnDestroyedPartAddedOrRemoved(DestroyedPart part)
	{
		if (Ship.OptionalBlueprintRenderer != null && Sim != null)
		{
			GetMatchingPart(part)?.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode, refreshDoors: true);
		}
	}

	/// <summary>
	/// Called when a blueprint part is added to the blueprints.
	/// </summary>
	private void OnBlueprintPartAdded(BlueprintPart blueprintPart)
	{
		Part matching = Ship.Parts.GetMatchingPart(blueprintPart);
		if (matching == null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsConstructionQueued(blueprintPart))
			{
				_unmatchedParts.Add(blueprintPart);
			}
		}
		else
		{
			ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
			if (optionalConstructionManager2 != null && optionalConstructionManager2.IsDeconstructionQueued(matching, includeUnderlying: true))
			{
				_unmatchedParts.Add(blueprintPart);
			}
		}
	}

	/// <summary>
	/// Called when a blueprint part is removed from the blueprints.
	/// </summary>
	private void OnBlueprintPartRemoving(object? _, PartRemovalArgs<BlueprintPart> args)
	{
		_unmatchedParts.Remove(args.Part);
	}

	/// <summary>
	/// Returns all of the adjacent cells that can be reached from the specified cell.
	/// </summary>
	private IEnumerable<IntVector2> GetAdjacentPassableCells(IntVector2 cell, PartRules? overrideCellType = null)
	{
		PartRules cellType = overrideCellType ?? base[cell].Rules;
		IntVector2 left = new IntVector2(cell.X - 1, cell.Y);
		IntVector2 right = new IntVector2(cell.X + 1, cell.Y);
		IntVector2 up = new IntVector2(cell.X, cell.Y - 1);
		IntVector2 down = new IntVector2(cell.X, cell.Y + 1);
		BlueprintPart leftPart = base[left];
		BlueprintPart rightPart = base[right];
		BlueprintPart upPart = base[up];
		BlueprintPart downPart = base[down];
		if (leftPart != null && !leftPart.IsWalledAgainst(cellType, cell))
		{
			yield return left;
		}
		if (rightPart != null && !rightPart.IsWalledAgainst(cellType, cell))
		{
			yield return right;
		}
		if (upPart != null && !upPart.IsWalledAgainst(cellType, cell))
		{
			yield return up;
		}
		if (downPart != null && !downPart.IsWalledAgainst(cellType, cell))
		{
			yield return down;
		}
	}

	/// <summary>
	/// Returns whether a temporary "lightweight" update is being done that will shortly be reversed.
	/// </summary>
	protected override bool IsDoingTempLightweightUpdate()
	{
		return IsDoingTempValidityCheckUpdate;
	}

	/// <summary>
	/// Adds the specified reasons to the current count of invalid reasons.
	/// </summary>
	private void AddInvalidReasons(InvalidReasons reasons)
	{
		if (reasons == InvalidReasons.None)
		{
			return;
		}
		InvalidReasons[] iNVALID_REASONS = INVALID_REASONS;
		foreach (InvalidReasons r in iNVALID_REASONS)
		{
			if ((reasons & r) != 0)
			{
				_invalidReasonCounts.TryGetValue(r, out var count);
				_invalidReasonCounts[r] = count + 1;
			}
		}
	}

	/// <summary>
	/// Subtracts the specified reasons from teh current count of invalid reasons.
	/// </summary>
	private void SubtractInvalidReasons(InvalidReasons reasons)
	{
		if (reasons == InvalidReasons.None)
		{
			return;
		}
		InvalidReasons[] iNVALID_REASONS = INVALID_REASONS;
		foreach (InvalidReasons r in iNVALID_REASONS)
		{
			if ((reasons & r) != 0)
			{
				int count = _invalidReasonCounts[r];
				if (count > 1)
				{
					_invalidReasonCounts[r] = count - 1;
				}
				else
				{
					_invalidReasonCounts.Remove(r);
				}
			}
		}
	}

	/// <summary>
	/// Called when construction of a part has been queued in the ConstructionManager.
	/// </summary>
	private void OnPartConstructionQueued(QueuedPartConstruction qpc)
	{
		if (qpc.IsUnderlying)
		{
			return;
		}
		BlueprintPart part = GetExactPart(qpc.Part);
		if (part != null)
		{
			_unmatchedParts.Remove(part);
			return;
		}
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			BlueprintPart underlyingBP = base[cell];
			if (underlyingBP != null)
			{
				Part underlying = underlyingBP.MatchingPhysicalPart;
				if (underlying != null && Ship.ConstructionManager.IsDeconstructionQueued(underlying, includeUnderlying: true))
				{
					_unmatchedParts.Add(underlyingBP);
				}
			}
		}
	}

	/// <summary>
	/// Called when construction of a part has been removed from the ConstructionManager.
	/// </summary>
	private void OnPartConstructionUnqueued(QueuedPartConstruction qpc)
	{
		if (qpc.IsUnderlying)
		{
			return;
		}
		BlueprintPart part = GetExactPart(qpc.Part);
		if (part != null && part.MatchingPhysicalPart == null)
		{
			_unmatchedParts.Add(part);
			return;
		}
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			BlueprintPart underlyingBP = base[cell];
			if (underlyingBP != null)
			{
				Part underlying = underlyingBP.MatchingPhysicalPart;
				if (underlying != null && !Ship.ConstructionManager.IsDeconstructionQueued(underlying, includeUnderlying: true))
				{
					_unmatchedParts.Remove(underlyingBP);
				}
			}
		}
	}

	/// <summary>
	/// Called when deconstruction of a part has been queued in the ConstructionManager.
	/// </summary>
	private void OnPartDeconstructionQueued(QueuedPartDeconstruction qpd)
	{
		BlueprintPart bp = GetMatchingPart(qpd.Part);
		if (bp != null)
		{
			_unmatchedParts.Add(bp);
		}
	}

	/// <summary>
	/// Called when deconstruction of a part has been removed from the ConstructionManager.
	/// </summary>
	private void OnPartDeconstructionUnqueued(QueuedPartDeconstruction qpd)
	{
		BlueprintPart bp = GetMatchingPart(qpd.Part);
		if (bp?.MatchingPhysicalPart != null)
		{
			_unmatchedParts.Remove(bp);
		}
	}
}
