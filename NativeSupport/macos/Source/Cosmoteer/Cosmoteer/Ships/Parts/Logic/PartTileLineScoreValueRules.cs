using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a <see cref="T:Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValue" /> component.
/// <i>(<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValue" />)</i>
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TileLineScoreValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTileLineScoreValueRules : BaseTileScoreValueRules
{
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public struct TileLine
	{
		[Serialize]
		[PortableHash]
		public IntVector2 Location = default;

		[Serialize]
		[PortableHash]
		public OrthogonalRotation Direction = OrthogonalRotation.Right;

		[Serialize]
		[PortableHash]
		public int MaxTiles = 0;

		[Serialize(Optional = true, DefaultValue = int.MaxValue)]
		[PortableHash]
		public int MaxOcclusionDistance = int.MaxValue;

		public TileLine()
		{
		}
	}

	[Serialize]
	[PortableHash]
	public TileLine Line;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartRules>>? BlockingPartIDs;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? BlockingPartCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ZeroScoreTilesBlock = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool EmptyTilesBlock;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff;

	/// <summary>
	/// The time interval between each line occlusion check and subsequent application of effects.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Time OcclusionCheckInterval;

	/// <summary>
	/// Whether other ships' shield arcs occlude the line.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool OccludedByShields;

	/// <summary>
	/// The hit effects applied to other ships intersecting a line.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? OcclusionHitEffects;

	/// <summary>
	/// The media effects played when other ships intersect a line.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? OcclusionContinuousMediaEffects;

	/// <summary>
	/// The component providing the value that the occluded score is multiplied by to calculate the effect scale.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? EffectScaleFactor;

	/// <summary>
	/// The value passed to media effects as intensity. Defaults to the effect scale if null.
	/// </summary>
	[Serialize(Optional = true)]
	public ModifiableFloat? MediaIntensity;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? CustomShapeMediaEffects;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? CustomShapeValueSource;

	[Serialize(Optional = true)]
	public IMaterial? BlueprintMaterial;

	[Serialize(Optional = true)]
	public float BlueprintLineWidthScale = 1f;

	[Serialize(Optional = true)]
	public string? ValueTextFormatKey;

	[Serialize(Optional = true)]
	public float TextValueScaleFactor = 1f;

	/// <summary>
	/// If not null, the line score as a fraction of this value is passed as a secondary text value.
	/// </summary>
	[Serialize(Optional = true)]
	public float? FractionalTextValueBasis;

	/// <summary>
	/// The value that the secondary text value is scaled by.
	/// </summary>
	[Serialize(Optional = true)]
	public float FractionalTextValueScaleFactor = 1f;

	public override int BlueprintSortOrder { get; protected set; } = 1;

	[MemberNotNullWhen(true, "OcclusionHitEffects")]
	public bool SupportsOcclusionChecking
	{
		[MemberNotNullWhen(true, "OcclusionHitEffects")]
		get
		{
			if (OcclusionHitEffects != null || OcclusionContinuousMediaEffects != null)
			{
				return OcclusionCheckInterval > 0f;
			}
			return false;
		}
	}

	public override PartComponent CreateComponent()
	{
		return new PartTileLineScoreValue(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartTileLineScoreValue(this);
	}

	static PartTileLineScoreValueRules()
	{
		BlueprintOverlayManager.RegisterOverlay(10000, () => new TileLineBlueprintOverlayRenderer());
	}

	public (int cellCount, float score) CalculateLineData(in TileLine line, PartRules partRules, IntVector2 partLocation, int partRotation, bool flipX, Func<IntVector2, PartRectType, PartInfo?> getPartAt, out IntVector2? blockedCell)
	{
		IntVector2 location = GetShipRelativeCell(in line, partRules, partLocation, partRotation, flipX);
		IntVector2 direction = GetShipRelativeDirection(in line, partRotation, flipX);
		(int, float) data = (0, 0f);
		for (int i = 0; i < line.MaxTiles; i++)
		{
			IntVector2 cell = location + direction * i;
			if (!TryGetCellScore(getPartAt, cell, out var cellScore))
			{
				data.Item1 = i;
				blockedCell = cell;
				return data;
			}
			cellScore = ApplyFalloff(cellScore, i, line.MaxTiles);
			data.Item2 += cellScore;
		}
		data.Item1 = line.MaxTiles;
		blockedCell = null;
		return data;
	}

	public float ApplyFalloff(float score, float distance, float maxDistance)
	{
		if (Falloff.Equals(0f))
		{
			return score;
		}
		return score * Mathx.Pow(Mathx.InverseLerp(maxDistance, 0f, distance), Falloff);
	}

	public bool TryGetCellScore(Func<IntVector2, PartRectType, PartInfo?> getPartAt, IntVector2 cell, out float score)
	{
		score = 0f;
		PartInfo? cellPart = getPartAt(cell, PartRectType);
		if (IsBlockedByCell(cell, cellPart))
		{
			return false;
		}
		score = GetScore(cellPart);
		if (ZeroScoreTilesBlock)
		{
			return score != 0f;
		}
		return true;
	}

	public bool IsBlockedByCell(IntVector2 cell, CommonBasePart? part)
	{
		return IsBlockedByCell(cell, (PartInfo?)part);
	}

	public bool IsBlockedByCell(IntVector2 cell, PartInfo? cellPart)
	{
		if (!cellPart.HasValue)
		{
			return EmptyTilesBlock;
		}
		if (BlockingPartIDs != null && BlockingPartIDs.Contains(cellPart.Value.Rules.ID))
		{
			return true;
		}
		HashSet<ID<PartCategory>> categories = BlockingPartCategories;
		if (categories == null)
		{
			return false;
		}
		foreach (ID<PartCategory> category in categories)
		{
			if (cellPart.Value.Rules.TypeCategories.Contains(category))
			{
				return true;
			}
		}
		return false;
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValueRules.GetLineArea(Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValueRules.TileLine@,System.Int32,Cosmoteer.Ships.Parts.PartRules,Halfling.Geometry.IntVector2,System.Int32,System.Boolean)" />
	public static IntRect GetLineArea(in TileLine line, int length, CommonBasePart part)
	{
		return GetLineArea(in line, length, part.Rules, part.Location, part.Rotation, part.FlipX);
	}

	/// <summary>
	/// Returns the ship-relative <see cref="T:Halfling.Geometry.IntRect" /> of a line.
	/// </summary>
	public static IntRect GetLineArea(in TileLine line, int length, PartRules partRules, IntVector2 partLocation, int partRotation, bool partFlipX)
	{
		IntRect start = new IntRect(GetShipRelativeCell(in line, partRules, partLocation, partRotation, partFlipX), in IntVector2.One);
		IntVector2 direction = GetShipRelativeDirection(in line, partRotation, partFlipX);
		return IntRect.BoundRects(in start, new IntRect(start.Location + direction * (length - 1), in IntVector2.One));
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValueRules.GetShipRelativeSegment(Cosmoteer.Ships.Parts.Logic.PartTileLineScoreValueRules.TileLine@,System.Int32,Cosmoteer.Ships.Parts.PartRules,Halfling.Geometry.IntVector2,System.Int32,System.Boolean)" />
	public static Segment GetShipRelativeSegment(in TileLine line, int length, CommonBasePart part)
	{
		return GetShipRelativeSegment(in line, length, part.Rules, part.Location, part.Rotation, part.FlipX);
	}

	/// <summary>
	/// Returns the ship-relative midpoint <see cref="T:Halfling.Geometry.Segment" /> of a line. 
	/// </summary>
	public static Segment GetShipRelativeSegment(in TileLine line, int length, PartRules partRules, IntVector2 partLocation, int partRotation, bool partFlipX)
	{
		Vector2 startCellCenter = (Vector2)GetShipRelativeCell(in line, partRules, partLocation, partRotation, partFlipX) + Vector2.Half;
		Vector2 direction = GetShipRelativeDirection(in line, partRotation, partFlipX);
		Segment segment = default;
		segment.Point1 = startCellCenter - direction * 0.5f;
		segment.Point2 = segment.Point1 + direction * (float)length;
		return segment;
	}

	public static IntVector2 GetShipRelativeCell(in TileLine line, CommonBasePart part)
	{
		return part.Rules.GetShipRelativeCell(line.Location, part.Location, part.Rotation, part.FlipX);
	}

	public static IntVector2 GetShipRelativeCell(in TileLine line, PartRules partRules, IntVector2 partLocation, int partRotation, bool partFlipX)
	{
		return partRules.GetShipRelativeCell(line.Location, partLocation, partRotation, partFlipX);
	}

	public static IntVector2 GetShipRelativeDirection(in TileLine line, CommonBasePart part)
	{
		return GetShipRelativeDirection(in line, part.Rotation, part.FlipX);
	}

	public static IntVector2 GetShipRelativeDirection(in TileLine line, int partRotation, bool partFlipX)
	{
		return line.Direction.GetShipRelative(partRotation, partFlipX).ToVector();
	}
}
