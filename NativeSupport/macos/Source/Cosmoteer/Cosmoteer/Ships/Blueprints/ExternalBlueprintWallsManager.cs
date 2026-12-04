using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Manages the sprites that create the external walls on a ship.
/// </summary>
internal class ExternalBlueprintWallsManager : SimpleShipComponent, IGeometryRefreshable
{
	private readonly Dictionary<IntVector2, ManagedShipQuad> _walls = new Dictionary<IntVector2, ManagedShipQuad>();

	private readonly HashSet<BlueprintPart> _updatedParts = new HashSet<BlueprintPart>();

	private BlueprintGraphicsMode? _mode;

	/// <summary>
	/// Gets the rules for the ship's external blueprint walls.
	/// </summary>
	public ExternalBlueprintWallRules Rules => Ship.Rules.Blueprints.ExternalWalls;

	/// <summary>
	/// Creates the ExternalBlueprintWallsManager for the specified ship.
	/// </summary>
	public ExternalBlueprintWallsManager(Ship ship)
		: base(ship)
	{
	}

	/// <summary>
	/// Refreshes the visibility of this component's graphics given the specified mode.
	/// Must be called at least once before any blueprints will be rendered.
	/// </summary>
	public void RefreshVisibility(BlueprintGraphicsMode mode)
	{
		if (!_mode.HasValue)
		{
			Ship.BlueprintParts.PartAdded += OnBlueprintPartAdded;
			Ship.BlueprintParts.PartRemoved += OnBlueprintPartRemoved;
			Ship.Parts.PartAdded += OnPhysicalPartAddedOrRemoved;
			Ship.Parts.PartRemoved += OnPhysicalPartAddedOrRemoved;
			Ship.DestroyedParts.PartAdded += OnDestroyedPartAddedOrRemoved;
			Ship.DestroyedParts.PartRemoved += OnDestroyedPartAddedOrRemoved;
		}
		if (mode == _mode)
		{
			return;
		}
		foreach (BlueprintPart bp in Ship.BlueprintParts)
		{
			_updatedParts.Add(bp);
		}
		Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		_mode = mode;
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		foreach (BlueprintPart part in _updatedParts)
		{
			UpdateCells(part);
		}
		_updatedParts.Clear();
	}

	/// <summary>
	/// Called when a blueprint part has been added.
	/// </summary>
	private void OnBlueprintPartAdded(BlueprintPart part)
	{
		if (!Ship.BlueprintParts.IsDoingTempValidityCheckUpdate)
		{
			_updatedParts.Add(part);
			Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		}
	}

	/// <summary>
	/// Called when a blueprint part has been removed.
	/// </summary>
	private void OnBlueprintPartRemoved(BlueprintPart part)
	{
		if (!Ship.BlueprintParts.IsDoingTempValidityCheckUpdate)
		{
			_updatedParts.Add(part);
			Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		}
	}

	/// <summary>
	/// Called when a physical part has been added to or removed from the ship.
	/// </summary>
	private void OnPhysicalPartAddedOrRemoved(Part part)
	{
		BlueprintPart matching = Ship.BlueprintParts.GetMatchingPart(part);
		if (matching != null)
		{
			_updatedParts.Add(matching);
			Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		}
	}

	/// <summary>
	/// Called when a destroyed part has been added to or removed from the ship.
	/// </summary>
	private void OnDestroyedPartAddedOrRemoved(DestroyedPart part)
	{
		BlueprintPart matching = Ship.BlueprintParts.GetMatchingPart(part);
		if (matching != null)
		{
			_updatedParts.Add(matching);
			Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		}
	}

	/// <summary>
	/// Updates the wall cells touching the specified part to match their surroundings.
	/// </summary>
	private void UpdateCells(BlueprintPart part)
	{
		foreach (IntVector2 cell in part.GetCells(PartRectType.Physical))
		{
			UpdateCell(cell);
		}
		foreach (IntVector2 cell2 in part.GetAdjacentCells(PartRectType.Physical, AdjacencyFlags.All))
		{
			UpdateCell(cell2);
		}
	}

	/// <summary>
	/// Updates the specified wall cell to match its surroundings.
	/// </summary>
	private void UpdateCell(IntVector2 cell)
	{
		byte sitCode = CalculateSitCode(cell);
		UpdateCell(cell, sitCode);
	}

	/// <summary>
	/// Updates the specified wall cell to match the specified situation code.
	/// </summary>
	private void UpdateCell(IntVector2 cell, byte sitCode)
	{
		UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(sitCode);
		Rand rand = App.Rand;
		AtlasSprite[][]? randomDamageLevelSprites = blendSprite.RandomDamageLevelSprites;
		int randomIndex = rand.Int32(0, (randomDamageLevelSprites != null) ? (randomDamageLevelSprites.Length - 1) : 0);
		AtlasSprite sprite = blendSprite.GetAtlasSpriteForDamage(randomIndex, 0f);
		if (_walls.TryGetValue(cell, out ManagedShipQuad wallQuad))
		{
			if (sprite != null)
			{
				wallQuad.SetSprite(sprite, Sim?.Clock);
				return;
			}
			wallQuad.Sprite = null;
			_walls.Remove(cell);
		}
		else if (sprite != null)
		{
			wallQuad = new ManagedShipQuad(Ship.BlueprintRenderer.ExternalWallQuads, sprite, 0, flipU: false, (Vector2)cell + Vector2.Half, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, Sim?.Clock);
			_walls.Add(cell, wallQuad);
		}
	}

	/// <summary>
	/// Returns the situation code for the specified cell.
	/// </summary>
	private byte CalculateSitCode(IntVector2 cell)
	{
		BlueprintPart ourPart = Ship.BlueprintParts[cell, PartRectType.Physical];
		if (ourPart != null && _mode == BlueprintGraphicsMode.Delta && (ourPart.MatchingPhysicalPart != null || ourPart.MatchingDestroyedPart != null))
		{
			ourPart = null;
		}
		AdjacencyFlags ourWalls = ourPart?.Rules.GetBlueprintInternalWalls(cell, ourPart.Location, ourPart.Rotation, ourPart.FlipX) ?? AdjacencyFlags.All;
		byte ret = 0;
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(-1, -1), AdjacencyFlags.TopLeft))
		{
			ret |= 0x80;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(0, -1), AdjacencyFlags.Top))
		{
			ret |= 0x40;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(1, -1), AdjacencyFlags.TopRight))
		{
			ret |= 0x20;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(1, 0), AdjacencyFlags.Right))
		{
			ret |= 0x10;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(1, 1), AdjacencyFlags.BottomRight))
		{
			ret |= 8;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(0, 1), AdjacencyFlags.Bottom))
		{
			ret |= 4;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(-1, 1), AdjacencyFlags.BottomLeft))
		{
			ret |= 2;
		}
		if (ShouldNotHaveWall(ourWalls, cell, cell + new IntVector2(-1, 0), AdjacencyFlags.Left))
		{
			ret |= 1;
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the current cell should *not* have walls separating it from an adjacent cell.
	/// </summary>
	private bool ShouldNotHaveWall(AdjacencyFlags ourWalls, IntVector2 ourCell, IntVector2 theirCell, AdjacencyFlags ourWallToCheck)
	{
		ourWalls &= ourWallToCheck;
		AdjacencyFlags theirWalls;
		if (Ship.BlueprintParts.HasVirtualInternalCell(ourCell, theirCell, (_mode == BlueprintGraphicsMode.Delta) ? new Predicate<BlueprintPart>(_Condition) : null))
		{
			theirWalls = AdjacencyFlags.All;
		}
		else
		{
			BlueprintPart theirPart = Ship.BlueprintParts[theirCell, PartRectType.Physical];
			if (theirPart != null && _mode == BlueprintGraphicsMode.Delta && (theirPart.MatchingPhysicalPart != null || theirPart.MatchingDestroyedPart != null))
			{
				theirPart = null;
			}
			theirWalls = theirPart?.Rules.GetBlueprintExternalWalls(theirCell, theirPart.Location, theirPart.Rotation, theirPart.FlipX) ?? AdjacencyFlags.None;
		}
		theirWalls &= ourWallToCheck.RotateFlip(2, flipX: false);
		return ourWalls == AdjacencyFlags.None || theirWalls == AdjacencyFlags.None;
		static bool _Condition(BlueprintPart bp)
		{
			if (bp.MatchingPhysicalPart == null)
			{
				return bp.MatchingDestroyedPart == null;
			}
			return false;
		}
	}
}
