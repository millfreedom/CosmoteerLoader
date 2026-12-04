using System;
using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies statuses to tiles within a grid-distance.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "GridStatusApplication")]
internal class GridStatusApplicationEffectRules : BaseStatusApplicationEffectRules
{
	private struct EffectValues
	{
		public required HitEffectParams EffectParams;

		public required float MaxCost;

		public required float MinDistance;

		public required float MaxDistance;

		public required float FalloffPadding;

		public required float Chance;

		public required float ValuePool;

		public required FalloffData Falloff;
	}

	private struct FalloffData
	{
		public required float Chance;

		public required float Value;

		public required float Duration;
	}

	private struct PooledCellData(GridSearch.FoundCell foundCell, float valueFactor, float falloffDistance)
	{
		public GridSearch.FoundCell FoundCell = foundCell;

		public float ValueFactor = valueFactor;

		public float FalloffDistance = falloffDistance;
	}

	private struct PooledCellPartData(GridSearch.FoundCell foundCell, float valueFactor, float falloffDistance, Part part)
	{
		public GridSearch.FoundCell FoundCell = foundCell;

		public float ValueFactor = valueFactor;

		public float FalloffDistance = falloffDistance;

		public Part Part = part;
	}

	/// <summary>
	/// The type of rect from the hit part to use as the set of source cells. If null, only the hit location cell is used.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType? HitPartSourceRectType;

	/// <summary>
	/// The maximum path cost to a cell for it to be affected.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableFloat MaxCost;

	/// <summary>
	/// The factor applied to cell cost based on the path direction's alignment with the initial hit direction.
	/// For example, a factor of 0.25 with a hit direction of (1,0) would result in 25% of the cost when pathing from cell (5,0) to (6,0), but 100% of the cost
	/// pathing from cell (5,0) to (5,1). 
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat HitDirectionCostFactor = 1f;

	/// <summary>
	/// The maximum grid-distance to a cell for it to be affected.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat MaxDistance = float.PositiveInfinity;

	/// <summary>
	/// The minimum grid-distance to a cell for it to be affected.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat MinDistance = 0f;

	/// <summary>
	/// Whether cell distance instead of cost is used to calculate falloff.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseDistanceForFalloff;

	/// <summary>
	/// The value added to the upper limit when calculating the effect of falloff.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "FalloffDistancePadding" })]
	[PortableHash]
	public ModifiableFloat FalloffPadding = 0f;

	/// <summary>
	/// The exponent for <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusChance" /> falloff over distance.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChanceFalloff = 0f;

	/// <summary>
	/// The exponent for <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusValue" /> falloff over distance.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValueFalloff = 0f;

	/// <summary>
	/// The exponent for <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusDuration" /> falloff over distance.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DurationFalloff = 0f;

	/// <summary>
	/// The value pool to split across the affected area, weighted according to falloff.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> StatusValuePool = new ModifiableFloat(0f);

	/// <summary>
	/// Whether the effect is allowed to apply a status to the same part more than once in a single hit.
	/// Only applicable to part-layer statuses.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowOverlappingApplications = true;

	/// <summary>
	/// Whether the applied value for each tile is divided by the tile area of the part.
	/// Only applicable to part-layer statuses. 
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DivideValueByPartArea;

	/// <summary>
	/// The pathing cost of non-empty tiles not otherwise included in <see cref="F:Cosmoteer.Simulation.HitEffects.GridStatusApplicationEffectRules.PartIDTileCosts" />, <see cref="F:Cosmoteer.Simulation.HitEffects.GridStatusApplicationEffectRules.PartCategoryTileCosts" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float DefaultTileCost = 1f;

	/// <summary>
	/// The pathing cost of empty tiles.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float EmptyTileCost = 1f;

	/// <summary>
	/// The pathing costs of tiles by part ID.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<PartRules>, float>? PartIDTileCosts;

	/// <summary>
	/// The pathing costs of tiles by part <see cref="F:Cosmoteer.Ships.Parts.PartRules.TypeCategories" />, not otherwise included in <see cref="F:Cosmoteer.Simulation.HitEffects.GridStatusApplicationEffectRules.PartIDTileCosts" />.
	/// A part's categories are evaluated in order.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<PartCategory>, float>? PartCategoryTileCosts;

	/// <summary>
	/// Whether pathing between tiles is blocked by walls.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool BlockedByWalls;

	/// <summary>
	/// Whether pathing between tiles requires part contiguity according to <see cref="F:Cosmoteer.Ships.Parts.PartRules.AllowedContiguity" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseContiguity;

	/// <summary>
	/// Whether diagonally separated parts can be considered contiguous for <see cref="F:Cosmoteer.Simulation.HitEffects.GridStatusApplicationEffectRules.UseContiguity" /> if both parts have contiguity on a side touching the vertex between them.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowVertexContiguity = true;

	/// <summary>
	/// Whether pathing across diagonals is allowed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowDiagonals;

	[GenericConstructor]
	protected GridStatusApplicationEffectRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	public override void DoEffect(HitEffectParams effectParams)
	{
		float statusChance = StatusChance.GetValue(effectParams);
		float maxCost = MaxCost.GetValue(effectParams);
		float minDistance = MinDistance.GetValue(effectParams);
		float maxDistance = MaxDistance.GetValue(effectParams);
		if (statusChance <= 0f || maxCost <= 0f || maxDistance <= 0f || maxDistance < minDistance)
		{
			return;
		}
		EffectValues values = new EffectValues
		{
			EffectParams = effectParams,
			MaxCost = maxCost,
			MinDistance = minDistance,
			MaxDistance = maxDistance,
			FalloffPadding = FalloffPadding.GetValue(effectParams),
			Chance = statusChance,
			ValuePool = BaseStatusApplicationEffectRules.EvaluateRangedValue<ModifiableFloat, float>(StatusValuePool, effectParams, effectParams.Sim.Rand),
			Falloff = new FalloffData
			{
				Chance = ChanceFalloff.GetValue(effectParams),
				Value = ValueFalloff.GetValue(effectParams),
				Duration = DurationFalloff.GetValue(effectParams)
			}
		};
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			TryAffectShip(effectParams.HitShip, in values);
		}
	}

	private void TryAffectShip(Ship? ship, in EffectValues values)
	{
		if (!Filter.ValidateHitShip(ship, values.EffectParams.SourceShip, values.EffectParams.SourcePlayerIndex, values.EffectParams.TargetShip))
		{
			return;
		}
		Vector2 shipHitPoint = ship.DetTransformPointFromWorld(values.EffectParams.WorldPoint);
		shipHitPoint = values.EffectParams.HitPart.PhysicalRect.ClampAndRoundPoint(shipHitPoint);
		IntVector2 sourceCell = Ship.GetCellFromShipLoc(shipHitPoint);
		Vector2 hitDirection = _GetHitDirection(in values);
		float hitDirectionFactor = HitDirectionCostFactor.GetValue(values.EffectParams);
		GridSearch search = new GridSearch();
		GridSearch.Parameters searchParams = new GridSearch.Parameters(values.MaxCost, _CostProvider, AllowDiagonals, (BlockedByWalls || UseContiguity) ? new GridSearch.CellFilter(GridSearchFilter) : null);
		IEnumerable<GridSearch.FoundCell> cells = _SearchCells(in values);
		switch (StatusType.Layer)
		{
		case StatusLayer.Tile:
			if (values.ValuePool == 0f)
			{
				AffectCells(ship, in values, cells);
			}
			else
			{
				AffectCellsPooled(ship, in values, cells);
			}
			break;
		case StatusLayer.Part:
			if (values.ValuePool == 0f)
			{
				AffectParts(ship, in values, cells);
			}
			else
			{
				AffectPartsPooled(ship, in values, cells);
			}
			break;
		default:
			throw new InvalidEnumArgumentException("Layer");
		}
		float _CostProvider(Ship s, IntVector2 l, IntVector2? p)
		{
			return GetTileCost(s, l, p, hitDirection, hitDirectionFactor);
		}
		Vector2 _GetHitDirection(in EffectValues reference)
		{
			return ship.DetTransformVectorFromWorld(Vector2.FromAngle(reference.EffectParams.WorldDirection));
		}
		IEnumerable<GridSearch.FoundCell> _SearchCells(in EffectValues reference)
		{
			PartRectType? hitPartSourceRectType = HitPartSourceRectType;
			if (hitPartSourceRectType.HasValue)
			{
				PartRectType rectType = hitPartSourceRectType.GetValueOrDefault();
				Part hitPart = reference.EffectParams.HitPart;
				if (hitPart != null)
				{
					return search.Search(hitPart.GetRect(rectType), ship, searchParams);
				}
			}
			return search.Search(sourceCell, ship, searchParams);
		}
	}

	private bool GridSearchFilter(Ship ship, IntVector2 location, IntVector2? previousCell)
	{
		IntVector2 previous;
		Part part;
		Part previousPart;
		if (previousCell.HasValue)
		{
			previous = previousCell.GetValueOrDefault();
			part = ship.Parts[location];
			if (part != null)
			{
				previousPart = ship.Parts[previous];
				if (previousPart != null)
				{
					if (_AreWallsValid())
					{
						return _IsContiguityValid();
					}
					return false;
				}
			}
			return true;
		}
		return true;
		bool _AreWallsValid()
		{
			if (BlockedByWalls)
			{
				return !part.IsWalledAgainst(previousPart, previous);
			}
			return true;
		}
		static (IntVector2 c1, IntVector2 c2) _GetCornerLocations(Part p1, Part p2, AdjacencyFlags corner)
		{
			if (corner.HasFlag(AdjacencyFlags.TopLeft))
			{
				return (c1: p1.Location, c2: p2.Rect.BottomRight);
			}
			if (corner.HasFlag(AdjacencyFlags.TopRight))
			{
				return (c1: p1.Rect.TopRight, c2: p2.Rect.BottomLeft);
			}
			if (corner.HasFlag(AdjacencyFlags.BottomRight))
			{
				return (c1: p1.Rect.BottomRight, c2: p2.Rect.TopLeft);
			}
			if (corner.HasFlag(AdjacencyFlags.BottomLeft))
			{
				return (c1: p1.Rect.BottomLeft, c2: p1.Rect.TopRight);
			}
			throw new ArgumentOutOfRangeException("corner");
		}
		bool _IsContiguityValid()
		{
			if (!UseContiguity || part == previousPart)
			{
				return true;
			}
			AdjacencyFlags allowedAdjacency = previousPart.Rules.GetAllowedContiguity(previousPart.Rotation, previousPart.FlipX);
			AdjacencyFlags cellAdjacency = previous.GetAdjacency(location);
			if (AllowVertexContiguity && (cellAdjacency & AdjacencyFlags.Corners) != 0 && _PartCornersIntersect(cellAdjacency))
			{
				cellAdjacency |= cellAdjacency.RotateFlipHalf(1, flipX: false) | cellAdjacency.RotateFlipHalf(7, flipX: false);
			}
			if ((cellAdjacency & allowedAdjacency) == 0)
			{
				return false;
			}
			AdjacencyFlags oppositeAdjacency = part.Rules.GetAllowedContiguity(Mathx.Wrap(part.Rotation + 2, 4), part.FlipX);
			return (cellAdjacency & oppositeAdjacency) != 0;
		}
		bool _PartCornersIntersect(AdjacencyFlags corner)
		{
			(IntVector2, IntVector2) cornerLocations = _GetCornerLocations(previousPart, part, corner);
			return cornerLocations.Item1 == cornerLocations.Item2;
		}
	}

	private void AffectCells(Ship ship, in EffectValues values, IEnumerable<GridSearch.FoundCell> cells)
	{
		TileStatusHandler handler = ship.Statuses.GetTileHandler(StatusType);
		foreach (GridSearch.FoundCell cell2 in cells)
		{
			GridSearch.FoundCell cell = cell2;
			if (handler.CanApplyStatus(cell.Location) && TryGetApplicationValues(ship, in values, in cell, out var value, out var maxValue, out var duration, out var initialDuration))
			{
				handler.ApplyStatus(cell.Location, duration, value, values.EffectParams.SourceShip, values.EffectParams.SourcePart, values.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
			}
		}
	}

	private void AffectCellsPooled(Ship ship, in EffectValues values, IEnumerable<GridSearch.FoundCell> cells)
	{
		TempList<PooledCellData> pooledCells = TempList<PooledCellData>.Alloc();
		TileStatusHandler handler = ship.Statuses.GetTileHandler(StatusType);
		float falloffLimit = GetFalloffLimit(in values);
		float totalPoolWeight = 0f;
		foreach (GridSearch.FoundCell cell2 in cells)
		{
			GridSearch.FoundCell foundCell = cell2;
			if (!(foundCell.GridDistance > values.MaxDistance) && handler.CanApplyStatus(foundCell.Location))
			{
				float cellFalloffDistance = GetCellFalloffValue(in foundCell, in values);
				if (_TestApplicationChance(cellFalloffDistance, in values))
				{
					float valueFactor = ApplyFalloff(1f, falloffLimit, cellFalloffDistance, values.Falloff.Value);
					pooledCells.Add(new PooledCellData(foundCell, valueFactor, cellFalloffDistance));
					totalPoolWeight += valueFactor;
				}
			}
		}
		float rawValue = GetValue(values.EffectParams);
		float rawMaxValue = GetMaxValue(values.EffectParams);
		foreach (PooledCellData cell in pooledCells)
		{
			float baseValue = rawValue * cell.ValueFactor;
			float maxValue = rawMaxValue * cell.ValueFactor;
			float pooledValue = cell.ValueFactor / totalPoolWeight * values.ValuePool;
			float duration = ApplyFalloff(GetDuration(values.EffectParams), falloffLimit, cell.FalloffDistance, values.Falloff.Duration);
			handler.ApplyStatus(initialDuration: (InitialStatusDuration == null) ? ((float?)null) : new float?(ApplyFalloff(InitialStatusDuration.GetValue(values.EffectParams), falloffLimit, cell.FalloffDistance, values.Falloff.Duration)), location: cell.FoundCell.Location, duration: duration, value: baseValue + pooledValue, sourceShip: values.EffectParams.SourceShip, sourcePart: values.EffectParams.SourcePart, sourcePlayerIndex: values.EffectParams.SourcePlayerIndex, resistingCollider: null, ignoreResistances: false, maxValue: maxValue);
		}
		bool _TestApplicationChance(float cellFalloffDistance2, in EffectValues reference)
		{
			float chance = ApplyFalloff(reference.Chance, falloffLimit, cellFalloffDistance2, reference.Falloff.Chance);
			return ship.Rand.Single() <= chance;
		}
	}

	private void AffectParts(Ship ship, in EffectValues values, IEnumerable<GridSearch.FoundCell> cells)
	{
		PartStatusHandler handler = ship.Statuses.GetPartHandler(StatusType);
		if (AllowOverlappingApplications)
		{
			_ApplyWithOverlap(in values);
		}
		else
		{
			_ApplyWithoutOverlap(in values);
		}
		void _ApplyWithOverlap(in EffectValues reference)
		{
			foreach (GridSearch.FoundCell cell2 in cells)
			{
				GridSearch.FoundCell cell = cell2;
				Part part = ship.Parts[cell.Location];
				if (part != null && handler.CanApplyStatus(part) && TryGetApplicationValues(ship, in reference, in cell, out var value, out var maxValue, out var duration, out var initialDuration))
				{
					if (DivideValueByPartArea)
					{
						value /= (float)part.Rect.Area;
					}
					handler.ApplyStatus(part, duration, value, reference.EffectParams.SourceShip, reference.EffectParams.SourcePart, reference.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
				}
			}
		}
		void _ApplyWithoutOverlap(in EffectValues reference)
		{
			TempHashSet<Part> appliedParts = TempHashSet<Part>.Alloc();
			foreach (GridSearch.FoundCell cell3 in cells)
			{
				GridSearch.FoundCell cell = cell3;
				Part part = ship.Parts[cell.Location];
				if (part != null && !appliedParts.Contains(part) && handler.CanApplyStatus(part) && TryGetApplicationValues(ship, in reference, in cell, out var value, out var maxValue, out var duration, out var initialDuration))
				{
					handler.ApplyStatus(part, duration, value, reference.EffectParams.SourceShip, reference.EffectParams.SourcePart, reference.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
				}
			}
		}
	}

	private void AffectPartsPooled(Ship ship, in EffectValues values, IEnumerable<GridSearch.FoundCell> cells)
	{
		PartStatusHandler handler = ship.Statuses.GetPartHandler(StatusType);
		float falloffLimit = GetFalloffLimit(in values);
		using (TempList<PooledCellPartData> pooledCells = TempList<PooledCellPartData>.Alloc())
		{
			float poolWeight = (AllowOverlappingApplications ? _GetCellsWithOverlap(in values, pooledCells) : _GetCellsWithoutOverlap(in values, pooledCells));
			float rawValue = GetValue(values.EffectParams);
			float rawMaxValue = GetMaxValue(values.EffectParams);
			foreach (PooledCellPartData cell in pooledCells)
			{
				float baseValue = rawValue * cell.ValueFactor;
				float maxValue = rawMaxValue * cell.ValueFactor;
				float pooledValue = cell.ValueFactor / poolWeight * values.ValuePool;
				float duration = ApplyFalloff(GetDuration(values.EffectParams), falloffLimit, cell.FalloffDistance, values.Falloff.Duration);
				float? num = ((InitialStatusDuration == null) ? ((float?)null) : new float?(ApplyFalloff(InitialStatusDuration.GetValue(values.EffectParams), falloffLimit, cell.FalloffDistance, values.Falloff.Duration)));
				handler.ApplyStatus(cell.Part, duration, baseValue + pooledValue, values.EffectParams.SourceShip, values.EffectParams.SourcePart, values.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, num, maxValue);
			}
		}
		float _GetCellData(in EffectValues reference, List<PooledCellPartData> results, GridSearch.FoundCell foundCell, Part part, bool divideByPartArea)
		{
			float cellFalloffDistance = GetCellFalloffValue(in foundCell, in reference);
			if (!_TestApplicationChance(cellFalloffDistance, in reference))
			{
				return 0f;
			}
			float valueFactor = ApplyFalloff(1f, falloffLimit, cellFalloffDistance, reference.Falloff.Value);
			if (divideByPartArea)
			{
				valueFactor /= (float)part.Rect.Area;
			}
			results.Add(new PooledCellPartData(foundCell, valueFactor, cellFalloffDistance, part));
			return valueFactor;
		}
		float _GetCellsWithOverlap(in EffectValues reference, List<PooledCellPartData> results)
		{
			float totalPoolWeight = 0f;
			foreach (GridSearch.FoundCell foundCell in cells)
			{
				Part part = ship.Parts[foundCell.Location];
				if (part != null && !(foundCell.GridDistance > reference.MaxDistance) && handler.CanApplyStatus(part))
				{
					totalPoolWeight += _GetCellData(in reference, results, foundCell, part, DivideValueByPartArea);
				}
			}
			return totalPoolWeight;
		}
		float _GetCellsWithoutOverlap(in EffectValues reference, List<PooledCellPartData> results)
		{
			TempHashSet<Part> previousParts = TempHashSet<Part>.Alloc();
			float totalPoolWeight = 0f;
			foreach (GridSearch.FoundCell foundCell in cells)
			{
				Part part = ship.Parts[foundCell.Location];
				if (part != null && !previousParts.Contains(part) && !(foundCell.GridDistance > reference.MaxDistance) && handler.CanApplyStatus(part))
				{
					totalPoolWeight += _GetCellData(in reference, results, foundCell, part, divideByPartArea: false);
				}
			}
			return totalPoolWeight;
		}
		bool _TestApplicationChance(float cellFalloffDistance, in EffectValues reference)
		{
			float chance = ApplyFalloff(reference.Chance, falloffLimit, cellFalloffDistance, reference.Falloff.Chance);
			return ship.Rand.Single() <= chance;
		}
	}

	private bool TryGetApplicationValues(Ship ship, in EffectValues values, in GridSearch.FoundCell cell, out float value, out float maxValue, out float duration, out float? initialDuration)
	{
		value = 0f;
		maxValue = 0f;
		duration = 0f;
		initialDuration = null;
		if (cell.GridDistance > values.MaxDistance)
		{
			return false;
		}
		float cellFalloff = GetCellFalloffValue(in cell, in values);
		float falloffLimit = GetFalloffLimit(in values);
		float chance = ApplyFalloff(values.Chance, falloffLimit, cellFalloff, values.Falloff.Chance);
		if (ship.Rand.Single() > chance)
		{
			return false;
		}
		value = ApplyFalloff(GetValue(values.EffectParams), falloffLimit, cellFalloff, values.Falloff.Value);
		maxValue = ApplyFalloff(GetMaxValue(values.EffectParams), falloffLimit, cellFalloff, values.Falloff.Chance);
		duration = ApplyFalloff(GetDuration(values.EffectParams), falloffLimit, cellFalloff, values.Falloff.Duration);
		initialDuration = ((InitialStatusDuration == null) ? ((float?)null) : new float?(ApplyFalloff(InitialStatusDuration.GetValue(values.EffectParams), falloffLimit, cellFalloff, values.Falloff.Duration)));
		return true;
	}

	/// <summary>
	/// Returns the effective maximum falloff distance based on the effect rules.
	/// </summary>
	private float GetFalloffLimit(in EffectValues values)
	{
		if (!UseDistanceForFalloff)
		{
			return values.MaxCost + values.FalloffPadding;
		}
		return values.MaxDistance - values.MinDistance + values.FalloffPadding;
	}

	/// <summary>
	/// Returns the effective falloff distance for a cell, based on the effect rules.
	/// </summary>
	private float GetCellFalloffValue(in GridSearch.FoundCell cell, in EffectValues values)
	{
		if (!UseDistanceForFalloff)
		{
			return cell.Cost;
		}
		return cell.GridDistance - values.MinDistance;
	}

	private static float ApplyFalloff(float value, float maxFalloffDistance, float cellFalloffDistance, float falloffExponent)
	{
		return value * Mathx.Pow(Mathx.InverseLerp(maxFalloffDistance, 0f, cellFalloffDistance), falloffExponent);
	}

	private float GetTileCost(Ship ship, IntVector2 location, IntVector2? previousCell, Vector2 hitDirection, float hitDirectionFactor)
	{
		float baseCost = GetTileCost(ship, location, previousCell) * ship.Rules.ShipScale;
		if (!previousCell.HasValue || hitDirectionFactor.Equals(1f))
		{
			return baseCost;
		}
		float projection = ((Vector2)location - (Vector2)previousCell.Value).Normalize().ScalarProjectOnto(in hitDirection);
		if (projection <= 0f)
		{
			return baseCost;
		}
		float projectionFactor = Mathx.Pow(projection, 2f);
		return baseCost * ((hitDirectionFactor - 1f) * projectionFactor + 1f);
	}

	private float GetTileCost(Ship ship, IntVector2 location, IntVector2? previousCell)
	{
		Part part = ship.Parts[location];
		if (part == null)
		{
			return EmptyTileCost;
		}
		Dictionary<ID<PartRules>, float>? partIDTileCosts = PartIDTileCosts;
		if (partIDTileCosts != null && partIDTileCosts.TryGetValue(part.Rules.ID, out var cost))
		{
			return cost;
		}
		foreach (ID<PartCategory> category in part.Rules.TypeCategories)
		{
			Dictionary<ID<PartCategory>, float>? partCategoryTileCosts = PartCategoryTileCosts;
			if (partCategoryTileCosts != null && partCategoryTileCosts.TryGetValue(category, out cost))
			{
				return cost;
			}
		}
		return DefaultTileCost;
	}
}
