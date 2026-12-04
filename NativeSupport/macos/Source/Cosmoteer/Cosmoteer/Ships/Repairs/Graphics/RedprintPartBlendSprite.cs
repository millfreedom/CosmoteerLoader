using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Ships.Repairs.Graphics;

/// <summary>
/// A component of DestroyedPart that renders a sprite that blends with the surrounding parts.
/// </summary>
internal class RedprintPartBlendSprite : DestroyedPartComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _quad;

	private byte _sitCode;

	/// <summary>
	/// Gets the rules for this RedprintPartBlendSprite.
	/// </summary>
	public new BlueprintPartBlendSpriteRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BlueprintPartBlendSpriteRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new RedprintPartBlendSprite.
	/// </summary>
	public RedprintPartBlendSprite(BlueprintPartBlendSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		if (_quad == null)
		{
			CreateQuads();
		}
		RecalculateSitCode();
		UpdateSprites();
	}

	/// <summary>
	/// Called when this component's destroyed part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		RedprintRenderer rr = Ship.OptionalRedprintRenderer;
		if (rr != null)
		{
			CreateQuads();
			rr.RegisterGeometryRefresh(this);
		}
		Part.AdjacentPartAdded += OnAdjacentPartAddedOrRemoved;
		Part.AdjacentPartRemoved += OnAdjacentPartAddedOrRemoved;
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		Ship.OptionalRedprintRenderer?.UnregisterGeometryRefresh(this);
		ClearSprites();
		_quad = null;
		Part.AdjacentPartAdded -= OnAdjacentPartAddedOrRemoved;
		Part.AdjacentPartRemoved -= OnAdjacentPartAddedOrRemoved;
	}

	/// <summary>
	/// Called when an adjacent part has been added or removed.
	/// </summary>
	private void OnAdjacentPartAddedOrRemoved(CommonBasePart adjPart)
	{
		Ship.OptionalRedprintRenderer?.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Clears the current sprites.
	/// </summary>
	private void ClearSprites()
	{
		if (_quad != null)
		{
			_quad.Sprite = null;
		}
	}

	/// <summary>
	/// Creates the managed ship quads.
	/// </summary>
	private void CreateQuads()
	{
		_quad = new ManagedShipQuad(Ship.RedprintRenderer.PartQuads, null, 0, flipU: false, Part.TransformPointFromRules(Rules.Location), Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, Part.Sim?.Clock);
	}

	/// <summary>
	/// Updates the sprites based on the current state of the blueprint part.
	/// </summary>
	private void UpdateSprites()
	{
		UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(_sitCode);
		Rand rand = App.Rand;
		AtlasSprite[][]? randomDamageLevelSprites = blendSprite.RandomDamageLevelSprites;
		int randomIndex = rand.Int32(0, (randomDamageLevelSprites != null) ? (randomDamageLevelSprites.Length - 1) : 0);
		_quad?.SetSprite(blendSprite.GetAtlasSpriteForDamage(randomIndex, 0f), Part.Sim?.Clock);
	}

	/// <summary>
	/// Recalculates the situation code based on the current surrounding part arrangement.
	/// </summary>
	private void RecalculateSitCode()
	{
		_sitCode = 0;
		IntVector2 loc = Part.Location + Rules.CellOffset;
		if (CanBlendWith(loc + new IntVector2(-1, -1), AdjacencyFlags.BottomRight))
		{
			_sitCode |= 128;
		}
		if (CanBlendWith(loc + new IntVector2(0, -1), AdjacencyFlags.Bottom))
		{
			_sitCode |= 64;
		}
		if (CanBlendWith(loc + new IntVector2(1, -1), AdjacencyFlags.BottomLeft))
		{
			_sitCode |= 32;
		}
		if (CanBlendWith(loc + new IntVector2(1, 0), AdjacencyFlags.Left))
		{
			_sitCode |= 16;
		}
		if (CanBlendWith(loc + new IntVector2(1, 1), AdjacencyFlags.TopLeft))
		{
			_sitCode |= 8;
		}
		if (CanBlendWith(loc + new IntVector2(0, 1), AdjacencyFlags.Top))
		{
			_sitCode |= 4;
		}
		if (CanBlendWith(loc + new IntVector2(-1, 1), AdjacencyFlags.TopRight))
		{
			_sitCode |= 2;
		}
		if (CanBlendWith(loc + new IntVector2(-1, 0), AdjacencyFlags.Right))
		{
			_sitCode |= 1;
		}
	}

	/// <summary>
	/// Returns whether this blend sprite can blend with the part at the specified cell.
	/// </summary>
	private bool CanBlendWith(IntVector2 cell, AdjacencyFlags checkWalls)
	{
		DestroyedPart part = Ship.DestroyedParts[cell, Rules.BlendCheckRectType];
		if (part == null)
		{
			return false;
		}
		if (Rules.RequireExternalWallsToBlend)
		{
			AdjacencyFlags partWalls = part.Rules.GetBlueprintExternalWalls(cell, part.Location, part.Rotation, part.FlipX);
			if ((partWalls & checkWalls) != checkWalls)
			{
				return false;
			}
		}
		if (Rules.BlendsWithCategories != null)
		{
			return part.Rules.TypeCategories.Any((ID<PartCategory> c) => Rules.BlendsWithCategories.Contains(c));
		}
		return true;
	}
}
