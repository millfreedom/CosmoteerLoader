using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// The base class for generator stages that place parts within a pre-defined ship shape.
/// Parts are placed according to a priority defined by the subclass.
/// </summary>
internal abstract class BasePlacePartsStage : GeneratorStage
{
	/// <summary>
	/// Returns less-than 0 if location b should be preferred over location a,
	/// or greater-than 0 if location a should be preferred over location b.
	/// </summary>
	protected delegate int LocationComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX);

	/// <summary>
	/// Stores the weight of each possible part rotation.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public class RotationFlipWeightValues
	{
		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotZeroWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotOneWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotTwoWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotThreeWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotZeroFlippedWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotOneFlippedWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotTwoFlippedWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public float RotThreeFlippedWeight = 1f;

		/// <summary>
		/// Returns a sequence of rotations in preference ordered, ordered randomly by their weight.
		/// </summary>
		public (int Rot, bool FlipX)[] PickRotationFlipSequence(Rand rand)
		{
			FloatRouletteWheel<(int, bool)> rw = new FloatRouletteWheel<(int, bool)>();
			if (RotZeroWeight > 0f)
			{
				rw.Add((0, false), RotZeroWeight);
			}
			if (RotOneWeight > 0f)
			{
				rw.Add((1, false), RotOneWeight);
			}
			if (RotTwoWeight > 0f)
			{
				rw.Add((2, false), RotTwoWeight);
			}
			if (RotThreeWeight > 0f)
			{
				rw.Add((3, false), RotThreeWeight);
			}
			if (RotZeroFlippedWeight > 0f)
			{
				rw.Add((0, true), RotZeroFlippedWeight);
			}
			if (RotOneFlippedWeight > 0f)
			{
				rw.Add((1, true), RotOneFlippedWeight);
			}
			if (RotTwoFlippedWeight > 0f)
			{
				rw.Add((2, true), RotTwoFlippedWeight);
			}
			if (RotThreeFlippedWeight > 0f)
			{
				rw.Add((3, true), RotThreeFlippedWeight);
			}
			if (rw.Count == 0)
			{
				throw new InvalidOperationException("Tried to pick a random weighted rotation sequence, but no rotations had positive weights.");
			}
			List<(int, bool)> ret = new List<(int, bool)>(rw.Count);
			while (rw.Count > 0)
			{
				(int, bool) value = rw.RemoveRandom(rand).Object;
				ret.Add(value);
			}
			return ret.ToArray();
		}
	}

	/// <summary>
	/// Specifies what strategy will be used to choose an optimal part location.
	/// </summary>
	public enum PartPlacementStrategy
	{
		None,
		Centralized,
		Protected,
		AlignWithSimilar
	}

	/// <summary>
	/// The list of part types that may be replaced by this stage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] ReplaceableParts;

	/// <summary>
	/// The maximum length to check to make sure contiguous paths won't be disconnected.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int ContiguousPathSearchLength = 16;

	/// <summary>
	/// Creates a new BasePlacePartsStage.
	/// </summary>
	protected BasePlacePartsStage()
	{
		ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
	}

	/// <summary>
	/// Reads a new BasePlacePartsStage from the specified GenericSerialReader.
	/// </summary>
	protected BasePlacePartsStage(GenericSerialReader reader)
		: base(reader)
	{
		if (ReplaceableParts == null)
		{
			ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
	}

	/// <summary>
	/// Attempts to find the ideal location for a part.
	/// </summary>
	/// <param name="ship">The ship being generated.</param>
	/// <param name="part">The type of part whose location we are searching for.</param>
	/// <param name="rot">The only valid rotation of the part.</param>
	/// <param name="flipX">The only valid flip-X of the part.</param>
	/// <param name="locationComparison">The comparison function used to compare part locations. The higher-valued location will be preferred.</param>
	/// <param name="rand">The random number generator.</param>
	/// <param name="foundLoc">Outputs the found location for the part, or IntRect.Zero if no location was found.</param>
	/// <returns>Whether a location was found.</returns>
	protected bool TryFindBestPartLocation(Ship ship, PartRules part, int rot, bool flipX, LocationComparison locationComparison, Rand rand, out IntRect foundLoc)
	{
		(int, bool)[] rotFlips = new (int, bool)[1] { (rot, flipX) };
		int foundRot;
		bool foundFlipX;
		return TryFindBestPartLocation(ship, part, rotFlips, locationComparison, rand, out foundLoc, out foundRot, out foundFlipX);
	}

	/// <summary>
	/// Attempts to find the ideal location for a part.
	/// </summary>
	/// <param name="ship">The ship being generated.</param>
	/// <param name="part">The type of part whose location we are searching for.</param>
	/// <param name="locationComparison">The comparison function used to compare part locations. The higher-valued location will be preferred.</param>
	/// <param name="rand">The random number generator.</param>
	/// <param name="foundLoc">Outputs the found location for the part, or IntRect.Zero if no location was found.</param>
	/// <param name="foundRot">Outputs the found rotation of the part, or 0 if no location was found.</param>
	/// <param name="foundFlipX">Outputs the found flip-X of the part, or false if no location was found.</param>
	/// <returns>Whether a location was found.</returns>
	protected bool TryFindBestPartLocation(Ship ship, PartRules part, LocationComparison locationComparison, Rand rand, out IntRect foundLoc, out int foundRot, out bool foundFlipX)
	{
		return TryFindBestPartLocation(ship, part, null, locationComparison, rand, out foundLoc, out foundRot, out foundFlipX);
	}

	/// <summary>
	/// Attempts to find the ideal location for a part.
	/// </summary>
	/// <param name="ship">The ship being generated.</param>
	/// <param name="part">The type of part whose location we are searching for.</param>
	/// <param name="rotFlipsInPreferenceOrder">The possible rotation/flip combinations of the part in preference order, or null to allow any rotation.</param>
	/// <param name="locationComparison">The comparison function used to compare part locations. The higher-valued location will be preferred.</param>
	/// <param name="rand">The random number generator.</param>
	/// <param name="foundLoc">Outputs the found location for the part, or IntRect.Zero if no location was found.</param>
	/// <param name="foundRot">Outputs the found rotation of the part, or 0 if no location was found.</param>
	/// <param name="foundFlipX">Outputs the found flip-X of the part, or false if no location was found.</param>
	/// <returns>Whether a location was found.</returns>
	protected bool TryFindBestPartLocation(Ship ship, PartRules part, (int Rot, bool Flip)[]? rotFlipsInPreferenceOrder, LocationComparison locationComparison, Rand rand, out IntRect foundLoc, out int foundRot, out bool foundFlipX)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (locationComparison == null)
		{
			throw new ArgumentNullException("locationComparison");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (rotFlipsInPreferenceOrder == null)
		{
			rotFlipsInPreferenceOrder = new (int, bool)[8]
			{
				(0, false),
				(1, false),
				(2, false),
				(3, false),
				(0, true),
				(1, true),
				(2, true),
				(3, true)
			};
			rand.RandomizeOrder(rotFlipsInPreferenceOrder);
		}
		List<IntVector2> locs = new List<IntVector2>(ship.BlueprintParts.Where(IsPartReplaceable).SelectMany((BlueprintPart p) => p.GetCells()));
		rand.RandomizeOrder(locs);
		IntRect? bestFound = null;
		int bestRot = 0;
		bool bestFlipX = false;
		(int, bool)[] array = rotFlipsInPreferenceOrder;
		for (int num = 0; num < array.Length; num++)
		{
			(int, bool) tuple = array[num];
			int r = tuple.Item1;
			bool f = tuple.Item2;
			for (int i = 0; i < locs.Count; i++)
			{
				IntRect loc = part.GetRect(locs[i] - part.GetPhysicalLocationOffset(r, f), r);
				IntRect physicalRect = part.GetPhysicalRect(loc.Location, r, f);
				IntRect bestPhysicalRect = (bestFound.HasValue ? part.GetPhysicalRect(bestFound.Value.Location, bestRot, bestFlipX) : IntRect.Zero);
				if ((!bestFound.HasValue || locationComparison(ship, physicalRect, r, f, bestPhysicalRect, bestRot, bestFlipX) > 0) && IsNewPartLocationValid(ship, part, loc.Location, r, f))
				{
					bestFound = loc;
					bestRot = r;
					bestFlipX = f;
				}
			}
		}
		if (bestFound.HasValue)
		{
			foundLoc = bestFound.Value;
			foundRot = bestRot;
			foundFlipX = bestFlipX;
			return true;
		}
		foundLoc = IntRect.Zero;
		foundRot = 0;
		foundFlipX = false;
		return false;
	}

	/// <summary>
	/// Attempts to find the ideal location for a part.
	/// </summary>
	/// <param name="ship">The ship being generated.</param>
	/// <param name="part">The type of part whose location we are searching for.</param>
	/// <param name="rotFlipsInPreferenceOrder">The possible rotation/flip combinations of the part in preference order, or null to allow any rotation.</param>
	/// <param name="locationComparison">The comparison function used to compare part locations. The higher-valued location will be preferred.</param>
	/// <param name="rand">The random number generator.</param>
	/// <param name="foundLoc">Outputs the found location for the part, or IntRect.Zero if no location was found.</param>
	/// <param name="foundRot">Outputs the found rotation of the part, or 0 if no location was found.</param>
	/// <param name="foundFlipX">Outputs the found flip-X of the part, or false if no location was found.</param>
	/// <returns>Whether a location was found.</returns>
	protected bool TryFindBestPartLocation(Ship ship, ID<PartRules> part, (int Rot, bool Flip)[] rotFlipsInPreferenceOrder, LocationComparison locationComparison, Rand rand, out IntRect foundLoc, out int foundRot, out bool foundFlipX)
	{
		PartRules pr = ship.Rules.PartsByID[part];
		return TryFindBestPartLocation(ship, pr, rotFlipsInPreferenceOrder, locationComparison, rand, out foundLoc, out foundRot, out foundFlipX);
	}

	/// <summary>
	/// Returns whether the specified location is valid for a new part to be added.
	/// </summary>
	protected virtual bool IsNewPartLocationValid(Ship ship, PartRules part, IntVector2 loc, int rot, bool flipX)
	{
		IntRect physicalRect = part.GetPhysicalRect(loc, rot, flipX);
		if (IsRectReplaceable(ship, physicalRect))
		{
			using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
			if (sui.TryAddBlueprintPart(part, loc, rot, flipX, mirrorPhysical: true, allowOverwrite: true, addDoors: false, hireCrew: false, out var _))
			{
				return NewPartHasAtLeastOneDoor(ship, part, loc, rot, flipX) && CheckPathSurroundingRemainsContiguous(ship, physicalRect);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified location is valid for a new part to be added.
	/// </summary>
	protected virtual bool IsNewPartLocationValid(Ship ship, ID<PartRules> part, IntVector2 loc, int rot, bool flipX)
	{
		PartRules pr = ship.Rules.PartsByID[part];
		return IsNewPartLocationValid(ship, pr, loc, rot, flipX);
	}

	/// <summary>
	/// Returns whether any existing passable cells surrounding the specified rect will remaining contiguous.
	/// </summary>
	protected bool CheckPathSurroundingRemainsContiguous(Ship ship, IntRect rect)
	{
		HashSet<IntVector2> passableCells = new HashSet<IntVector2>();
		foreach (IntVector2 adjCell in rect.GetAdjacentCells(includeCorners: false))
		{
			BlueprintPart adjPart = ship.BlueprintParts[adjCell, PartRectType.Physical];
			if (adjPart != null)
			{
				IntVector2 localCell;
				if (adjCell.X < rect.Left)
				{
					localCell = new IntVector2(adjCell.X + 1, adjCell.Y);
				}
				else if (adjCell.X >= rect.Right)
				{
					localCell = new IntVector2(adjCell.X - 1, adjCell.Y);
				}
				else
				{
					localCell = ((adjCell.Y >= rect.Top) ? new IntVector2(adjCell.X, adjCell.Y - 1) : new IntVector2(adjCell.X, adjCell.Y + 1));
				}
				BlueprintPart localPart = ship.BlueprintParts[localCell, PartRectType.Physical];
				if (localPart != null && !adjPart.IsWalledAgainst(localPart, localCell))
				{
					passableCells.Add(adjCell);
				}
			}
		}
		if (passableCells.Count == 0)
		{
			return true;
		}
		IntVector2 startCell = passableCells.First();
		foreach (var item in ship.Paths.BreadthFirstPassabilitySearch(startCell, ContiguousPathSearchLength, (IntVector2 c) => !rect.Contains(in c)))
		{
			passableCells.Remove(item.Cell);
			if (passableCells.Count == 0)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether every cell in the specified rectangle is replaceable.
	/// </summary>
	protected virtual bool IsRectReplaceable(Ship ship, IntRect rect)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (IntVector2 cell in rect)
		{
			BlueprintPart part = ship.BlueprintParts[cell];
			if (part == null || !IsPartReplaceable(part))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified part is replaceable.
	/// </summary>
	protected virtual bool IsPartReplaceable(BlueprintPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		return GeneratorStage.MatchesAnyID(part, ReplaceableParts);
	}

	/// <summary>
	/// Returns whether a part placed at the specified location can have at least one door,
	/// assuming that it requires doors.
	/// </summary>
	protected static bool NewPartHasAtLeastOneDoor(Ship ship, PartRules part, IntVector2 loc, int rot, bool flipX)
	{
		if (!part.GeneratorRequiresDoor)
		{
			return true;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		sui.TryAddBlueprintPart(part, loc, rot, flipX, mirrorPhysical: false, allowOverwrite: true, addDoors: true, hireCrew: false, out var _, force: true);
		return sui.BlueprintDoorsToAdd.Count > 0;
	}

	/// <summary>
	/// Returns whether the specified cell is an existing cell and is adjacent to the ship's exterior.
	/// </summary>
	protected static bool IsCellAdjacentToExterior(Ship ship, IntVector2 cell, bool includeDiagonals)
	{
		if (!ship.Parts.HasPartAt(cell))
		{
			return false;
		}
		if (includeDiagonals)
		{
			IntVector2 topLeft = new IntVector2(cell.X - 1, cell.Y - 1);
			IntVector2 topRight = new IntVector2(cell.X + 1, cell.Y - 1);
			IntVector2 bottomLeft = new IntVector2(cell.X - 1, cell.Y + 1);
			IntVector2 bottomRight = new IntVector2(cell.X + 1, cell.Y + 1);
			if (!ship.Parts.HasPartAt(topLeft) || !ship.Parts.HasPartAt(topRight) || !ship.Parts.HasPartAt(bottomLeft) || !ship.Parts.HasPartAt(bottomRight))
			{
				return true;
			}
		}
		IntVector2 left = new IntVector2(cell.X - 1, cell.Y);
		IntVector2 right = new IntVector2(cell.X + 1, cell.Y);
		IntVector2 top = new IntVector2(cell.X, cell.Y - 1);
		IntVector2 bottom = new IntVector2(cell.X, cell.Y + 1);
		if (ship.Parts.HasPartAt(left) && ship.Parts.HasPartAt(right) && ship.Parts.HasPartAt(top))
		{
			return !ship.Parts.HasPartAt(bottom);
		}
		return true;
	}

	/// <summary>
	/// Returns a LocationComparison for the specified strategy.
	/// </summary>
	protected static LocationComparison GetComparisonForStrategy(PartPlacementStrategy strategy)
	{
		return strategy switch
		{
			PartPlacementStrategy.None => (LocationComparison)DefaultComparison, 
			PartPlacementStrategy.Centralized => CentralizedComparison, 
			PartPlacementStrategy.Protected => ProtectedComparison, 
			PartPlacementStrategy.AlignWithSimilar => AlignWithSimilarComparison, 
			_ => throw new NotSupportedException($"Unknown PartPlacementStrategy '{strategy}'."), 
		};
	}

	/// <summary>
	/// Returns no preference between the specified locations.
	/// </summary>
	protected static int DefaultComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		return 0;
	}

	/// <summary>
	/// Compares two possible part locations, returning the one that is closest to the center of the ship.
	/// </summary>
	protected static int CentralizedComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		Vector2 center = ship.LocalCenter;
		float sqrDistA = center.DistanceSquaredTo((Vector2)aLoc.IntCenter);
		return center.DistanceSquaredTo((Vector2)bLoc.IntCenter).CompareTo(sqrDistA);
	}

	/// <summary>
	/// Compares two possible part locations, returning the one that is deepest inside the ship.
	/// </summary>
	protected static int ProtectedComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		return GetProtectionDepth(ship, aLoc) - GetProtectionDepth(ship, bLoc);
	}

	/// <summary>
	/// Returns the number of cells from the specified location to the exterior of the ship.
	/// </summary>
	protected static int GetProtectionDepth(Ship ship, IntRect loc)
	{
		int depth = 0;
		HashSet<IntVector2> found = new HashSet<IntVector2>(loc);
		HashSet<IntVector2> toExpand = new HashSet<IntVector2>(loc.GetBorderCells());
		HashSet<IntVector2> justExpanded = new HashSet<IntVector2>();
		while (toExpand.Count > 0)
		{
			foreach (IntVector2 item in toExpand)
			{
				IntVector2 cell = item;
				foreach (IntVector2 adjCell in new IntRect(in cell, in IntVector2.One).GetAdjacentCells(includeCorners: false))
				{
					if (!ship.Parts.HasPartAt(adjCell))
					{
						return depth;
					}
					if (!found.Contains(adjCell))
					{
						found.Add(cell);
						justExpanded.Add(adjCell);
					}
				}
			}
			Util.Swap(ref toExpand, ref justExpanded);
			justExpanded.Clear();
			depth++;
		}
		return depth;
	}

	/// <summary>
	/// Compares two possible part location, returning a preference for the one that aligns with the edge of an existing part.
	/// Only works for parts with size greater than 1x1.
	/// </summary>
	protected static int AlignWithSimilarComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		return CountAlignedParts(ship, aLoc) - CountAlignedParts(ship, bLoc);
	}

	/// <summary>
	/// Returns the number of existing parts that align with the specified potential part location.
	/// </summary>
	protected static int CountAlignedParts(Ship ship, IntRect loc)
	{
		HashSet<BlueprintPart> foundParts = new HashSet<BlueprintPart>();
		foreach (IntVector2 cell in loc.GetAdjacentCells(includeCorners: true))
		{
			BlueprintPart p = ship.BlueprintParts[cell];
			if (p != null && p.Rect.Area > 1)
			{
				IntRect pRect = p.Rect;
				if ((pRect.X == loc.X && pRect.Width == loc.Width) || (pRect.Y == loc.Y && pRect.Height == loc.Height))
				{
					foundParts.Add(p);
				}
			}
		}
		return foundParts.Count;
	}
}
