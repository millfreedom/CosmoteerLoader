using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a blendable part sprite component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BlendSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartBlendSpriteRules : OperationalChainablePartComponentRules
{
	private Dictionary<byte, UnambiguousBlendSprite>? _unambiguousSprites;

	[Serialize]
	public AmbiguousBlendSprite[] AmbiguousSprites;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	public ID<PartCategory>[]? BlendsWithCategories;

	[Serialize(Optional = true)]
	public bool AlwaysBlendWithSelf;

	[Serialize(Optional = true)]
	public PartRectType BlendCheckRectType;

	[Serialize(Optional = true)]
	public bool AllowUndefinedBlendSprites;

	[Serialize(Optional = true)]
	public bool RequireExternalWallsToBlend;

	[Serialize(Optional = true)]
	public bool UseConstructionProgressAsDamage;

	[Serialize(Optional = true)]
	public IntVector2 CellOffset;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? GetColorFrom;

	/// <summary>
	/// Returns the unambiguous blend sprite for the specified situation code.
	/// </summary>
	public UnambiguousBlendSprite GetUnambiguousSprite(byte sitCode)
	{
		if (_unambiguousSprites == null)
		{
			_unambiguousSprites = new Dictionary<byte, UnambiguousBlendSprite>();
			AmbiguousBlendSprite.CreateUnambiguousSprites(AmbiguousSprites, _unambiguousSprites, AllowUndefinedBlendSprites);
		}
		return _unambiguousSprites[sitCode];
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartBlendSprite(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (!(layerID == Layer))
		{
			yield break;
		}
		AmbiguousBlendSprite[] ambiguousSprites = AmbiguousSprites;
		foreach (AmbiguousBlendSprite abs in ambiguousSprites)
		{
			AtlasSprite[][] randomDamageLevelSprites = abs.RandomDamageLevelSprites;
			foreach (AtlasSprite[] damageLevels in randomDamageLevelSprites)
			{
				AtlasSprite[] array = damageLevels;
				for (int k = 0; k < array.Length; k++)
				{
					yield return array[k];
				}
			}
		}
	}

	/// <summary>
	/// Calculates the situation code of the specified part based on the current surrounding part arrangement.
	/// </summary>
	public byte CalculateSitCode(Part part, IntVector2 rulesCell = default(IntVector2))
	{
		byte sitCode = 0;
		IntVector2 loc = part.Rules.GetShipRelativeCell(rulesCell, part.Location, part.Rotation, part.FlipX);
		Ship ship = part.Ship;
		if (CanBlendWith(ship, part, loc + new IntVector2(-1, -1), AdjacencyFlags.BottomRight))
		{
			sitCode |= 0x80;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(0, -1), AdjacencyFlags.Bottom))
		{
			sitCode |= 0x40;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(1, -1), AdjacencyFlags.BottomLeft))
		{
			sitCode |= 0x20;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(1, 0), AdjacencyFlags.Left))
		{
			sitCode |= 0x10;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(1, 1), AdjacencyFlags.TopLeft))
		{
			sitCode |= 8;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(0, 1), AdjacencyFlags.Top))
		{
			sitCode |= 4;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(-1, 1), AdjacencyFlags.TopRight))
		{
			sitCode |= 2;
		}
		if (CanBlendWith(ship, part, loc + new IntVector2(-1, 0), AdjacencyFlags.Right))
		{
			sitCode |= 1;
		}
		return Mathx.BitShiftWrapped(sitCode, -2 * part.Rotation);
	}

	/// <summary>
	/// Returns whether this blend sprite can blend with the part at the specified cell.
	/// </summary>
	private bool CanBlendWith(Ship ship, Part self, IntVector2 cell, AdjacencyFlags checkWalls)
	{
		Part part = ship.Parts[cell, BlendCheckRectType];
		if (part == null)
		{
			return false;
		}
		if (part == self)
		{
			return true;
		}
		if (RequireExternalWallsToBlend)
		{
			AdjacencyFlags partWalls = part.Rules.GetExternalWalls(cell, part.Location, part.Rotation, part.FlipX);
			if ((partWalls & checkWalls) != checkWalls)
			{
				return false;
			}
		}
		if (BlendsWithCategories != null)
		{
			return part.Rules.TypeCategories.Any((ID<PartCategory> c) => BlendsWithCategories.Contains(c));
		}
		return true;
	}
}
