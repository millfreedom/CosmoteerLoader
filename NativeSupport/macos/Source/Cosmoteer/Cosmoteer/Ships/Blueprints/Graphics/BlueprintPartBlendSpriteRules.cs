using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Repairs.Graphics;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Stores rules for a blendable blueprint part sprite.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BlueprintBlendSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class BlueprintPartBlendSpriteRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public Vector2 Location;

	[Serialize]
	public AmbiguousBlendSprite[] AmbiguousSprites;

	[Serialize(Optional = true)]
	public ID<PartCategory>[]? BlendsWithCategories;

	[Serialize(Optional = true)]
	public PartRectType BlendCheckRectType;

	[Serialize(Optional = true)]
	public bool AllowUndefinedBlendSprites;

	[Serialize(Optional = true)]
	public bool RequireExternalWallsToBlend;

	[Serialize(Optional = true)]
	public IntVector2 CellOffset;

	private Dictionary<byte, UnambiguousBlendSprite>? _unambiguousSprites;

	/// <summary>
	/// Creates a new blueprint component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartBlendSprite(this);
	}

	/// <summary>
	/// Creates a new destroyed component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override DestroyedPartComponent CreateDestroyedComponent()
	{
		return new RedprintPartBlendSprite(this);
	}

	/// <summary>
	/// Returns all of the blueprint atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetBlueprintAtlasSprites()
	{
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
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		byte sitCode = CalculateSitCode(IntVector2.Zero, data.GetPartAt);
		AtlasSprite[][] damageLevels = GetUnambiguousSprite(sitCode).RandomDamageLevelSprites;
		if (damageLevels != null && damageLevels.Length != 0 && damageLevels[0].Length != 0)
		{
			AtlasSprite sprite = damageLevels[0][0];
			Vector2 partCenter = (Vector2)data.TopLeft + (Vector2)data.PartRules.GetSize(data.Rotation) / 2f;
			Vector2 spriteOffset = sprite.Offset;
			if (data.FlipX)
			{
				spriteOffset.X = 0f - spriteOffset.X;
			}
			Vector2 spriteCenter = partCenter + (Location - (Vector2)data.PartRules.Size / 2f + spriteOffset).RotateAroundOrigin(data.Radians);
			Vector2 spriteSize = sprite.Size;
			Rect rect = new Rect(spriteCenter - spriteSize / 2f, in spriteSize);
			ShipBlueprintRules blueprintRules = data.PartRules.ShipRules.Blueprints;
			App.Graphics.SetToMaterial(data.IsValid ? blueprintRules.Material : blueprintRules.InvalidMaterial);
			GraphicsManager graphics = App.Graphics;
			Texture[]? atlasTextures = blueprintRules.AtlasTextures;
			graphics.Texture = ((atlasTextures != null) ? atlasTextures[sprite.SubLayerIndex] : null);
			App.Graphics.Draw<AtlasQuad>(new AtlasQuad(rect, sprite.GetAnimationStartTime(null), 1f, sprite, data.PartRules.ShipRules.ShipScale, 0, data.FlipX));
		}
	}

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
	/// Calculates a situation code for a given location occupied by this sprite.
	/// </summary>
	/// <param name="getPartAt">A function that will return the type of part at the specified location, or null if there is no part in that location.</param>
	public byte CalculateSitCode(IntVector2 loc, Func<IntVector2, PartRectType, PartInfo?> getPartAt)
	{
		if (getPartAt == null)
		{
			throw new ArgumentNullException("getPartAt");
		}
		byte sitCode = 0;
		loc += CellOffset;
		if (CanBlendWith(loc + new IntVector2(-1, -1), AdjacencyFlags.BottomRight, getPartAt))
		{
			sitCode |= 0x80;
		}
		if (CanBlendWith(loc + new IntVector2(0, -1), AdjacencyFlags.Bottom, getPartAt))
		{
			sitCode |= 0x40;
		}
		if (CanBlendWith(loc + new IntVector2(1, -1), AdjacencyFlags.BottomLeft, getPartAt))
		{
			sitCode |= 0x20;
		}
		if (CanBlendWith(loc + new IntVector2(1, 0), AdjacencyFlags.Left, getPartAt))
		{
			sitCode |= 0x10;
		}
		if (CanBlendWith(loc + new IntVector2(1, 1), AdjacencyFlags.TopLeft, getPartAt))
		{
			sitCode |= 8;
		}
		if (CanBlendWith(loc + new IntVector2(0, 1), AdjacencyFlags.Top, getPartAt))
		{
			sitCode |= 4;
		}
		if (CanBlendWith(loc + new IntVector2(-1, 1), AdjacencyFlags.TopRight, getPartAt))
		{
			sitCode |= 2;
		}
		if (CanBlendWith(loc + new IntVector2(-1, 0), AdjacencyFlags.Right, getPartAt))
		{
			sitCode |= 1;
		}
		return sitCode;
	}

	/// <summary>
	/// Returns whether this sprite will blend with the specified kind of part.
	/// </summary>
	public bool CanBlendWith(IntVector2 cell, AdjacencyFlags checkWalls, Func<IntVector2, PartRectType, PartInfo?> getPartAt)
	{
		PartInfo? part = getPartAt(cell, BlendCheckRectType);
		if (part.HasValue)
		{
			PartInfo p = part.GetValueOrDefault();
			if (RequireExternalWallsToBlend)
			{
				AdjacencyFlags partWalls = p.Rules.GetBlueprintExternalWalls(cell, p.Location, p.Rotation, p.FlipX);
				if ((partWalls & checkWalls) != checkWalls)
				{
					return false;
				}
			}
			if (BlendsWithCategories != null)
			{
				return p.Rules.TypeCategories.Any((ID<PartCategory> c) => BlendsWithCategories.Contains(c));
			}
			return true;
		}
		return false;
	}
}
