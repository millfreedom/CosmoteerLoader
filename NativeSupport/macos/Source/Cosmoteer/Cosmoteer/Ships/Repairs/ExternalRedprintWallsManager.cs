using System.Collections.Generic;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// Manages the sprites that create the external walls on a ship.
/// </summary>
internal class ExternalRedprintWallsManager : SimpleShipComponent, IGeometryRefreshable
{
	private readonly Dictionary<IntVector2, ManagedShipQuad> _walls = new Dictionary<IntVector2, ManagedShipQuad>();

	private readonly HashSet<DestroyedPart> _updatedParts = new HashSet<DestroyedPart>();

	/// <summary>
	/// Gets the rules for the ship's external redprint walls.
	/// </summary>
	public ExternalBlueprintWallRules Rules => Ship.Rules.Blueprints.ExternalWalls;

	/// <summary>
	/// Creates the ExternalRedprintWallsManager for the specified ship.
	/// </summary>
	public ExternalRedprintWallsManager(Ship ship)
		: base(ship)
	{
		foreach (DestroyedPart dp in ship.DestroyedParts)
		{
			OnDestroyedPartAdded(dp);
		}
		ship.DestroyedParts.PartAdded += OnDestroyedPartAdded;
		ship.DestroyedParts.PartRemoved += OnDestroyedPartRemoved;
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		foreach (DestroyedPart part in _updatedParts)
		{
			UpdateCells(part);
		}
		_updatedParts.Clear();
	}

	/// <summary>
	/// Called when a destroyed part has been added.
	/// </summary>
	private void OnDestroyedPartAdded(DestroyedPart part)
	{
		_updatedParts.Add(part);
		Ship.OptionalRedprintRenderer?.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Called when a destroyed part has been removed.
	/// </summary>
	private void OnDestroyedPartRemoved(DestroyedPart part)
	{
		_updatedParts.Add(part);
		Ship.OptionalRedprintRenderer?.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Updates the wall cells touching the specified part to match their surroundings.
	/// </summary>
	private void UpdateCells(DestroyedPart part)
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
			wallQuad = new ManagedShipQuad(Ship.RedprintRenderer.ExternalWallQuads, sprite, 0, flipU: false, (Vector2)cell + Vector2.Half, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, Sim?.Clock);
			_walls.Add(cell, wallQuad);
		}
	}

	/// <summary>
	/// Returns the situation code for the specified cell.
	/// </summary>
	private byte CalculateSitCode(IntVector2 cell)
	{
		DestroyedPart ourPart = Ship.DestroyedParts[cell, PartRectType.Physical];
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
		if (Ship.DestroyedParts.HasVirtualInternalCell(ourCell, theirCell))
		{
			theirWalls = AdjacencyFlags.All;
		}
		else
		{
			DestroyedPart theirPart = Ship.DestroyedParts[theirCell, PartRectType.Physical];
			theirWalls = theirPart?.Rules.GetBlueprintExternalWalls(theirCell, theirPart.Location, theirPart.Rotation, theirPart.FlipX) ?? AdjacencyFlags.None;
		}
		theirWalls &= ourWallToCheck.RotateFlip(2, flipX: false);
		return ourWalls == AdjacencyFlags.None || theirWalls == AdjacencyFlags.None;
	}
}
