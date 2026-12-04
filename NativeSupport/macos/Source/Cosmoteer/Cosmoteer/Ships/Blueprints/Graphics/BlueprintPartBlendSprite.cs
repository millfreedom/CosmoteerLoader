using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// A component of BlueprintPart that renders a sprite that blends with the surrounding parts.
/// </summary>
internal class BlueprintPartBlendSprite : BaseBlueprintPartGraphicsComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _validQuad;

	private ManagedShipQuad? _invalidQuad;

	private byte _sitCode;

	/// <summary>
	/// Gets the rules for this BlueprintPartBlendSprite.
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
	/// Hooks up a new BlueprintPartBlendSprite to the specified BlueprintPart.
	/// </summary>
	public BlueprintPartBlendSprite(BlueprintPartBlendSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		RecalculateSitCode();
		UpdateSprites();
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be created.
	/// </summary>
	protected override void CreateGraphics()
	{
		CreateQuads();
		Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		Part.IsValidChanged += OnPartValidityChanged;
		Part.AdjacentPartAdded += OnAdjacentPartAddedOrRemoved;
		Part.AdjacentPartRemoved += OnAdjacentPartAddedOrRemoved;
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be destroyed.
	/// </summary>
	protected override void DestroyGraphics()
	{
		Part.IsValidChanged -= OnPartValidityChanged;
		Ship.BlueprintRenderer.UnregisterGeometryRefresh(this);
		ClearSprites();
		_validQuad = null;
		_invalidQuad = null;
		Part.AdjacentPartAdded -= OnAdjacentPartAddedOrRemoved;
		Part.AdjacentPartRemoved -= OnAdjacentPartAddedOrRemoved;
	}

	/// <summary>
	/// Called when the part's IsValid property has changed.
	/// </summary>
	private void OnPartValidityChanged(object? sender, EventArgs e)
	{
		UpdateSprites();
	}

	/// <summary>
	/// Called when an adjacent part has been added or removed.
	/// </summary>
	private void OnAdjacentPartAddedOrRemoved(CommonBasePart adjPart)
	{
		Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Clears the current sprites.
	/// </summary>
	private void ClearSprites()
	{
		if (_validQuad != null)
		{
			_validQuad.Sprite = null;
		}
		if (_invalidQuad != null)
		{
			_invalidQuad.Sprite = null;
		}
	}

	/// <summary>
	/// Creates the managed ship quads.
	/// </summary>
	private void CreateQuads()
	{
		Vector2 loc = Part.TransformPointFromRules(Rules.Location);
		float shipScale = Ship.WorldUniformScale;
		_validQuad = new ManagedShipQuad(Ship.BlueprintRenderer.PartQuads2, null, 0, flipU: false, loc, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
		_invalidQuad = new ManagedShipQuad(Ship.BlueprintRenderer.InvalidPartQuads2, null, 0, flipU: false, loc, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
	}

	/// <summary>
	/// Updates the sprites based on the current state of the blueprint part.
	/// </summary>
	private void UpdateSprites()
	{
		if (_validQuad != null)
		{
			if (Part.IsValid)
			{
				UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(_sitCode);
				Rand rand = App.Rand;
				AtlasSprite[][]? randomDamageLevelSprites = blendSprite.RandomDamageLevelSprites;
				int randomIndex = rand.Int32(0, (randomDamageLevelSprites != null) ? (randomDamageLevelSprites.Length - 1) : 0);
				_validQuad.SetSprite(blendSprite.GetAtlasSpriteForDamage(randomIndex, 0f), Part.Sim?.Clock);
			}
			else
			{
				_validQuad.Sprite = null;
			}
		}
		if (_invalidQuad != null)
		{
			if (!Part.IsValid)
			{
				UnambiguousBlendSprite blendSprite2 = Rules.GetUnambiguousSprite(_sitCode);
				Rand rand2 = App.Rand;
				AtlasSprite[][]? randomDamageLevelSprites2 = blendSprite2.RandomDamageLevelSprites;
				int randomIndex2 = rand2.Int32(0, (randomDamageLevelSprites2 != null) ? (randomDamageLevelSprites2.Length - 1) : 0);
				_invalidQuad.SetSprite(blendSprite2.GetAtlasSpriteForDamage(randomIndex2, 0f), Part.Sim?.Clock);
			}
			else
			{
				_invalidQuad.Sprite = null;
			}
		}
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
		BlueprintPart part = Ship.BlueprintParts[cell, Rules.BlendCheckRectType];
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
