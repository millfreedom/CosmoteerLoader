using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Geometry;
using Halfling.Pathfinding;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Finds crew paths through a ship's blueprints.
/// </summary>
internal class BlueprintPathfinder : AStarPathfinder<IntVector2>
{
	/// <summary>
	/// Provides node information to the AStarPathfinder.
	/// </summary>
	private class NodeProvider : INodeProvider<IntVector2>
	{
		private readonly BlueprintPartsManager _parts;

		private readonly BlueprintDoorsManager _doors;

		private readonly ShipUpdateInfo? _sui;

		/// <summary>
		/// Creates a NodeProvider for the specified ship.
		/// </summary>
		public NodeProvider(Ship ship, ShipUpdateInfo? sui)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			if (sui != null && sui.Ship != ship)
			{
				throw new ArgumentException("ShipUpdateInfo's ship does not match the specified ship.");
			}
			_parts = ship.BlueprintParts;
			_doors = ship.BlueprintDoors;
			_sui = sui;
		}

		/// <summary>
		/// Returns an enumerator that iterates through the nodes adjacent to the specified node.
		/// </summary>
		public IEnumerable<IntVector2> GetAdjacentNodes(IntVector2 cell)
		{
			PartInfo fromPart = GetPart(cell).Value;
			if (_TestCell(new IntVector2(cell.X - 1, cell.Y), TravelDirection.Left))
			{
				yield return new IntVector2(cell.X - 1, cell.Y);
			}
			if (_TestCell(new IntVector2(cell.X + 1, cell.Y), TravelDirection.Right))
			{
				yield return new IntVector2(cell.X + 1, cell.Y);
			}
			if (_TestCell(new IntVector2(cell.X, cell.Y - 1), TravelDirection.Up))
			{
				yield return new IntVector2(cell.X, cell.Y - 1);
			}
			if (_TestCell(new IntVector2(cell.X, cell.Y + 1), TravelDirection.Down))
			{
				yield return new IntVector2(cell.X, cell.Y + 1);
			}
			bool _TestCell(IntVector2 intVector, TravelDirection dir)
			{
				if (fromPart.Rules.CrewSpeedFactor.GetSpeed(dir, fromPart.Rotation, fromPart.FlipX) <= 0f)
				{
					return false;
				}
				PartInfo? part = GetPart(intVector);
				if (!part.HasValue)
				{
					return false;
				}
				PartInfo toPart = part.GetValueOrDefault();
				if (toPart.Rules.CrewSpeedFactor.GetSpeed(dir, toPart.Rotation, toPart.FlipX) <= 0f)
				{
					return false;
				}
				if (fromPart.Rules.IsTravelBlocked(cell, dir, fromPart.Location, fromPart.Rotation, fromPart.FlipX))
				{
					return false;
				}
				if (toPart.Rules.IsTravelBlocked(intVector, dir.Opposite(), toPart.Location, toPart.Rotation, toPart.FlipX))
				{
					return false;
				}
				if (toPart != fromPart && fromPart.Rules.IsWalledAgainst(toPart.Rules))
				{
					DoorLocation doorLoc = DoorLocation.BetweenRectAndCell(fromPart.PhysicalRect, intVector);
					if (!GetDoor(doorLoc).HasValue)
					{
						return false;
					}
				}
				return true;
			}
		}

		/// <summary>
		/// Returns the distance between the specified adjacent nodes.
		/// </summary>
		public float GetDistanceBetween(IntVector2 cell1, IntVector2 cell2)
		{
			PartInfo p1 = GetPart(cell1).Value;
			PartInfo p2 = GetPart(cell2).Value;
			TravelDirection dir = ShipCrew.DirectionFromVector(cell1 - cell2);
			float speed1 = p1.Rules.CrewSpeedFactor.GetSpeed(dir, p1.Rotation, p1.FlipX);
			float speed2 = p2.Rules.CrewSpeedFactor.GetSpeed(dir, p2.Rotation, p2.FlipX);
			return 0.5f / speed1 + 0.5f / speed2;
		}

		/// <summary>
		/// Returns the estimated the distance between the specified not-necessarily-adjacent nodes.
		/// </summary>
		public float EstimateDistanceBetween(IntVector2 cell1, IntVector2 cell2)
		{
			return cell1.ManhattanDistanceTo(in cell2);
		}

		/// <summary>
		/// Returns the info for the part at the specified cell, or null if there is no such part.
		/// </summary>
		public PartInfo? GetPart(IntVector2 cell)
		{
			if (_sui != null)
			{
				return _sui.GetCurrentBlueprintPartAtCell(cell, PartRectType.Physical);
			}
			return _parts[cell, PartRectType.Physical];
		}

		/// <summary>
		/// Returns the info for the door at the specified location, or null if there is no such door.
		/// </summary>
		private DoorInfo? GetDoor(DoorLocation loc)
		{
			if (_sui != null)
			{
				return _sui.GetCurrentBlueprintDoorAtLocation(loc);
			}
			BlueprintDoor door = _doors[loc];
			if (door == null)
			{
				return null;
			}
			return door;
		}
	}

	private new readonly NodeProvider _nodeProvider;

	private readonly Ship _ship;

	/// <summary>
	/// Creates a new BlueprintPathfinder for the specified ship.
	/// </summary>
	/// <param name="sui">Any pending ship modifications that should be taken into consideration and assumed to be reality.</param>
	public BlueprintPathfinder(Ship ship, ShipUpdateInfo? sui = null)
		: base((INodeProvider<IntVector2>)new NodeProvider(ship, sui))
	{
		_nodeProvider = (NodeProvider)base._nodeProvider;
		_ship = ship;
	}

	/// <summary>
	/// Returns whether the specified part has any paths leading outside of it.
	/// </summary>
	public bool HasPathToOutside(PartInfo part, bool requireWalled = false)
	{
		IntRect rect = part.PhysicalRect;
		foreach (var item in FindAllShortestPaths(rect))
		{
			(IntVector2, float) path = item;
			if (!rect.Contains(in path.Item1))
			{
				if (!requireWalled)
				{
					return true;
				}
				PartInfo? part2 = _nodeProvider.GetPart(path.Item1);
				if (part2.HasValue && part2.GetValueOrDefault().Rules.IsWalledAgainst(part.Rules))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Gets the path from the specified part to the nearest crew source.
	/// </summary>
	public float GetPathToNearestCrewSource(PartInfo part, ICollection<IntVector2> path)
	{
		using (IEnumerator<(IntVector2, float)> enumerator = FindAllShortestPaths(part.PhysicalRect, _FilterCrewSource, 5000).GetEnumerator())
		{
			if (enumerator.MoveNext())
			{
				(IntVector2, float) pair = enumerator.Current;
				return FindShortestPath(part.PhysicalRect, pair.Item1, path);
			}
		}
		return float.PositiveInfinity;
		bool _FilterCrewSource(IntVector2 cell)
		{
			PartInfo p = _nodeProvider.GetPart(cell).Value;
			if (p != part)
			{
				return p.Rules.CrewCapacity > 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the path from the specified part to the nearest resource supplier of the specified type.
	/// </summary>
	public float GetPathToNearestResourceSupplier(PartInfo part, ID<ResourceRules> resourceType, Func<PartInfo, ID<PartToggleGuiRules>, int> getToggleMode, ICollection<IntVector2> path)
	{
		bool allowIntermediateSuppliers = !part.Rules.CanBeResourceSupplierForType(resourceType);
		using (IEnumerator<(IntVector2, float)> enumerator = FindAllShortestPaths(part.PhysicalRect, _FilterResourceSupplier, 5000).GetEnumerator())
		{
			if (enumerator.MoveNext())
			{
				(IntVector2, float) pair = enumerator.Current;
				return FindShortestPath(part.PhysicalRect, pair.Item1, path);
			}
		}
		return float.PositiveInfinity;
		bool _FilterResourceSupplier(IntVector2 cell)
		{
			PartInfo p = _nodeProvider.GetPart(cell).Value;
			if (p != part && p.Rules.CanBeResourceSupplierForType(resourceType) && (allowIntermediateSuppliers || !p.Rules.CanBeResourceSupplierTargetForType(resourceType)))
			{
				return _ValidateResourceSupplierMode(p, cell, p.Rules.Components);
			}
			return false;
		}
		bool _ValidateResourceSupplierMode(PartInfo p, IntVector2 cell, IEnumerable<PartComponentRules> components)
		{
			foreach (PartComponentRules pcr in components)
			{
				if (!(pcr is BaseResourceStorageRules storage))
				{
					if (!(pcr is FlexResourceGridRules frgr))
					{
						if (pcr is PartToggledComponentsRules toggledComponents && (toggledComponents.IncludeInBlueprints == PartToggledComponentsRules.IncludeInBlueprintsMode.True || (toggledComponents.IncludeInBlueprints == PartToggledComponentsRules.IncludeInBlueprintsMode.Dynamic && toggledComponents.IsBlueprintToggleOn(p.Rules, (ID<PartToggleGuiRules> id) => getToggleMode(p, id)))) && _ValidateResourceSupplierMode(p, cell, toggledComponents.Components))
						{
							return true;
						}
					}
					else if (frgr.GridRect.Contains(p.Rules.GetRulesRelativeCell(cell, p.Location, p.Rotation, p.FlipX)) && _ship.Metadata.GetFlexResourceGridType(cell) == resourceType)
					{
						return true;
					}
				}
				else if ((!(storage is TypedResourceGridRules trgr) || trgr.GridRect.Contains(p.Rules.GetRulesRelativeCell(cell, p.Location, p.Rotation, p.FlipX))) && storage.SuppliesResources && storage.ResourceType == resourceType)
				{
					return true;
				}
			}
			return false;
		}
	}
}
