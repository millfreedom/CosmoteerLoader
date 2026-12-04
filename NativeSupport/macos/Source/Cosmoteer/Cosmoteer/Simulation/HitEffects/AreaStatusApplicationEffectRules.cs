using System.Collections.Generic;
using System.ComponentModel;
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
/// Applies statuses within an area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "AreaStatusApplication")]
internal class AreaStatusApplicationEffectRules : BaseStatusApplicationEffectRules
{
	[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
	private struct AffectedCell(IntVector2 cell, float sqrDistance)
	{
		public required IntVector2 Cell = cell;

		public required float SqrDistance = sqrDistance;
	}

	private struct EffectData
	{
		public required HitEffectParams EffectParams;

		public required Ship Ship;

		public required Circle ShipCircle;

		public required float Chance;

		public required float ChanceFalloff;

		public required float ValueFalloff;

		public required float DurationFalloff;

		public required float InnerRadius;

		public required IEnumerable<AffectedCell> Cells;
	}

	/// <summary>
	/// The radius within which targets will be affected.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	/// <summary>
	/// The inner radius within which cells will be ignored.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? ExclusionRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChanceFalloff = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValueFalloff = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DurationFalloff = 0f;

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
	/// Whether only the hit ship should be affected.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AffectHitShipOnly;

	[GenericConstructor]
	protected AreaStatusApplicationEffectRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	public override void DoEffect(HitEffectParams effectParams)
	{
		float statusChance = StatusChance.GetValue(effectParams);
		float radius = Radius.GetValue(effectParams);
		if (statusChance <= 0f || radius <= 0f)
		{
			return;
		}
		Circle worldCircle = new Circle(effectParams.WorldPoint, radius);
		float chanceFalloff = ChanceFalloff.GetValue(effectParams);
		float valueFalloff = ValueFalloff.GetValue(effectParams);
		float durationFalloff = DurationFalloff.GetValue(effectParams);
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (AffectHitShipOnly)
			{
				TryAffectShip(effectParams, effectParams.HitShip, worldCircle, statusChance, chanceFalloff, valueFalloff, durationFalloff);
			}
			else
			{
				TryAffectShips(effectParams, worldCircle, statusChance, chanceFalloff, valueFalloff, durationFalloff);
			}
		}
	}

	private void TryAffectShips(HitEffectParams effectParams, Circle worldCircle, float chance, float chanceFalloff, float valueFalloff, float durationFalloff)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		effectParams.Sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			TryAffectShip(effectParams, ship, worldCircle, chance, chanceFalloff, valueFalloff, durationFalloff);
		}
	}

	private void TryAffectShip(HitEffectParams effectParams, Ship? ship, Circle worldCircle, float chance, float chanceFalloff, float valueFalloff, float durationFalloff)
	{
		if (Filter.ValidateHitShip(ship, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
		{
			Circle shipCircle = ship.DetTransformShapeFromWorld(worldCircle);
			float? exclusionRadius = ExclusionRadius?.GetValue(effectParams);
			float sqrExclusionRadius = exclusionRadius?.Squared() ?? (-1f);
			EffectData data = new EffectData
			{
				Chance = chance,
				ChanceFalloff = chanceFalloff,
				ValueFalloff = valueFalloff,
				DurationFalloff = durationFalloff,
				EffectParams = effectParams,
				Ship = ship,
				ShipCircle = shipCircle,
				InnerRadius = exclusionRadius.GetValueOrDefault(),
				Cells = GetAffectedCells(ship, shipCircle, sqrExclusionRadius, effectParams.Flags)
			};
			switch (StatusType.Layer)
			{
			case StatusLayer.Tile:
				AffectCells(in data);
				break;
			case StatusLayer.Part:
				AffectParts(in data);
				break;
			default:
				throw new InvalidEnumArgumentException("Layer");
			}
		}
	}

	private void AffectCells(in EffectData data)
	{
		TileStatusHandler handler = data.Ship.Statuses.GetTileHandler(StatusType);
		foreach (AffectedCell cell in data.Cells)
		{
			if (handler.CanApplyStatus(cell.Cell) && TestApplyChance(in data, cell.SqrDistance, out var value, out var maxValue, out var duration, out var initialDuration))
			{
				handler.ApplyStatus(cell.Cell, duration, value, data.EffectParams.SourceShip, data.EffectParams.SourcePart, data.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
			}
		}
	}

	private void AffectParts(in EffectData data)
	{
		PartStatusHandler handler = data.Ship.Statuses.GetPartHandler(StatusType);
		if (AllowOverlappingApplications)
		{
			_ApplyWithOverlap(in data);
		}
		else
		{
			_ApplyWithoutOverlap(in data);
		}
		void _ApplyWithOverlap(in EffectData reference)
		{
			foreach (AffectedCell cell in reference.Cells)
			{
				Part part = reference.Ship.Parts[cell.Cell];
				if (part != null && handler.CanApplyStatus(part) && TestApplyChance(in reference, cell.SqrDistance, out var value, out var maxValue, out var duration, out var initialDuration))
				{
					if (DivideValueByPartArea)
					{
						value /= (float)part.Rect.Area;
					}
					handler.ApplyStatus(part, duration, value, reference.EffectParams.SourceShip, reference.EffectParams.SourcePart, reference.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
				}
			}
		}
		void _ApplyWithoutOverlap(in EffectData reference)
		{
			TempHashSet<Part> appliedParts = TempHashSet<Part>.Alloc();
			foreach (AffectedCell cell in reference.Cells)
			{
				Part part = reference.Ship.Parts[cell.Cell];
				if (part != null && !appliedParts.Contains(part) && handler.CanApplyStatus(part) && TestApplyChance(in reference, cell.SqrDistance, out var value, out var maxValue, out var duration, out var initialDuration))
				{
					handler.ApplyStatus(part, duration, value, reference.EffectParams.SourceShip, reference.EffectParams.SourcePart, reference.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, initialDuration, maxValue);
				}
			}
		}
	}

	private IEnumerable<AffectedCell> GetAffectedCells(Ship ship, Circle shipCircle, float sqrExclusionRadius, HitEffectFlags flags)
	{
		int x0 = (int)Mathx.Floor(shipCircle.Center.X - shipCircle.Radius);
		int x1 = (int)Mathx.Floor(shipCircle.Center.X + shipCircle.Radius);
		int y0 = (int)Mathx.Floor(shipCircle.Center.Y - shipCircle.Radius);
		int y1 = (int)Mathx.Floor(shipCircle.Center.Y + shipCircle.Radius);
		float sqrRadius = shipCircle.Radius.Squared();
		for (int i = y0; i <= y1; i++)
		{
			for (int j = x0; j <= x1; j++)
			{
				float sqrDist = new Vector2((float)j + 0.5f, (float)i + 0.5f).DistanceSquaredTo(in shipCircle.Center);
				IntVector2 cell = new IntVector2(j, i);
				if (sqrDist <= sqrRadius && sqrDist > sqrExclusionRadius && Filter.ValidateHitPart(ship.Parts[cell], flags))
				{
					yield return new AffectedCell(cell, sqrDist);
				}
			}
		}
	}

	private bool TestApplyChance(in EffectData data, float sqrDistance, out float value, out float maxValue, out float duration, out float? initialDuration)
	{
		float distance = Mathx.Sqrt(sqrDistance) - data.InnerRadius;
		float falloffRadius = data.ShipCircle.Radius - data.InnerRadius;
		float chance = ApplyFalloff(data.Chance, falloffRadius, distance, data.ChanceFalloff);
		if (data.Ship.Rand.Single() < chance)
		{
			value = ApplyFalloff(GetValue(data.EffectParams), falloffRadius, distance, data.ValueFalloff);
			maxValue = ApplyFalloff(GetMaxValue(data.EffectParams), falloffRadius, distance, data.ValueFalloff);
			duration = ApplyFalloff(GetDuration(data.EffectParams), falloffRadius, distance, data.DurationFalloff);
			initialDuration = ((InitialStatusDuration == null) ? ((float?)null) : new float?(ApplyFalloff(InitialStatusDuration.GetValue(data.EffectParams), falloffRadius, distance, data.DurationFalloff)));
			return true;
		}
		value = 0f;
		maxValue = 0f;
		duration = 0f;
		initialDuration = null;
		return false;
	}

	private static float ApplyFalloff(float value, float radius, float distance, float falloff)
	{
		return value * Mathx.Pow(Mathx.InverseLerp(radius, 0f, distance), falloff);
	}
}
