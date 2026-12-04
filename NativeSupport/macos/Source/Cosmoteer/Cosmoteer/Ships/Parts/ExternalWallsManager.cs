using System.Collections.Generic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Manages the sprites that create the external walls on a ship.
/// </summary>
internal class ExternalWallsManager : SimpleShipComponent, IGeometryRefreshable
{
	private readonly Dictionary<IntVector2, ManagedShipQuad> _walls = new Dictionary<IntVector2, ManagedShipQuad>();

	private readonly Dictionary<IntVector2, ManagedShipQuad> _roofWalls = new Dictionary<IntVector2, ManagedShipQuad>();

	private readonly HashSet<Part> _updatedParts = new HashSet<Part>();

	/// <summary>
	/// Gets the rules for the ship's external walls.
	/// </summary>
	public ExternalWallRules Rules => Ship.Rules.ExternalWalls;

	/// <summary>
	/// Gets the rules for the ship's external roof walls.
	/// </summary>
	public ExternalWallRules RoofRules => Ship.Rules.ExternalRoofWalls;

	/// <summary>
	/// Creates the ExternalWallsManager for the specified ship.
	/// </summary>
	public ExternalWallsManager(Ship ship)
		: base(ship)
	{
		ship.Parts.PartAdded += OnPartAdded;
		ship.Parts.PartRemoved += OnPartRemoved;
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		foreach (Part part in _updatedParts)
		{
			UpdateCells(part);
		}
		_updatedParts.Clear();
	}

	/// <summary>
	/// Called when a part has been added to the ship.
	/// </summary>
	private void OnPartAdded(Part part)
	{
		if (!part.IsUnderConstruction)
		{
			_updatedParts.Add(part);
			Ship.Renderer.RegisterGeometryRefresh(this);
			part.HealthChanged += OnPartHealthChanged;
		}
	}

	/// <summary>
	/// Called when a part has been removed from the ship.
	/// </summary>
	private void OnPartRemoved(Part part)
	{
		if (!part.IsUnderConstruction)
		{
			_updatedParts.Add(part);
			Ship.Renderer.RegisterGeometryRefresh(this);
			part.HealthChanged -= OnPartHealthChanged;
		}
	}

	/// <summary>
	/// Called when the health of a part has changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		_updatedParts.Add(part);
		Ship.Renderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Updates the wall cells touching the specified part to match their surroundings.
	/// </summary>
	private void UpdateCells(Part part)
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
		float damageFraction = CalculateDamageFraction(cell, sitCode);
		float shipScale = Ship.WorldUniformScale;
		UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(sitCode);
		Rand rand = App.Rand;
		AtlasSprite[][]? randomDamageLevelSprites = blendSprite.RandomDamageLevelSprites;
		int randomIndex = rand.Int32(0, (randomDamageLevelSprites != null) ? (randomDamageLevelSprites.Length - 1) : 0);
		AtlasSprite sprite = blendSprite.GetAtlasSpriteForDamage(randomIndex, damageFraction);
		if (_walls.TryGetValue(cell, out ManagedShipQuad quad))
		{
			if (sprite != null)
			{
				quad.SetSprite(sprite, Sim?.Clock);
			}
			else
			{
				quad.Sprite = null;
				_walls.Remove(cell);
			}
		}
		else if (sprite != null)
		{
			quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), sprite, 0, flipU: false, (Vector2)cell + Vector2.Half, Vector2.Zero, Direction.Zero, shipScale, Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Sim?.Clock);
			_walls.Add(cell, quad);
		}
		UnambiguousBlendSprite blendSprite2 = RoofRules.GetUnambiguousSprite(sitCode);
		Rand rand2 = App.Rand;
		AtlasSprite[][]? randomDamageLevelSprites2 = blendSprite2.RandomDamageLevelSprites;
		int randomIndex2 = rand2.Int32(0, (randomDamageLevelSprites2 != null) ? (randomDamageLevelSprites2.Length - 1) : 0);
		AtlasSprite sprite2 = blendSprite2.GetAtlasSpriteForDamage(randomIndex2, damageFraction);
		if (_roofWalls.TryGetValue(cell, out ManagedShipQuad quad2))
		{
			if (sprite2 != null)
			{
				quad2.SetSprite(sprite2, Sim?.Clock);
				return;
			}
			quad2.Sprite = null;
			_roofWalls.Remove(cell);
		}
		else if (sprite2 != null)
		{
			quad2 = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(RoofRules.Layer), sprite2, 0, flipU: false, (Vector2)cell + Vector2.Half, Vector2.Zero, Direction.Zero, shipScale, Color.White, Ship.Rules.RenderLayers[RoofRules.Layer].Inflate, 1f, Sim?.Clock);
			_roofWalls.Add(cell, quad2);
		}
	}

	/// <summary>
	/// Returns the situation code for the specified cell.
	/// </summary>
	private byte CalculateSitCode(IntVector2 cell)
	{
		Part ourPart = Ship.Parts[cell];
		AdjacencyFlags ourWalls = ((ourPart != null && !ourPart.IsUnderConstruction) ? ourPart.Rules.GetInternalWalls(cell, ourPart.Location, ourPart.Rotation, ourPart.FlipX) : AdjacencyFlags.All);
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
		if (Ship.Parts.HasVirtualInternalCell(ourCell, theirCell))
		{
			theirWalls = AdjacencyFlags.All;
		}
		else
		{
			Part theirPart = Ship.Parts[theirCell];
			theirWalls = ((theirPart != null && !theirPart.IsUnderConstruction) ? theirPart.Rules.GetExternalWalls(theirCell, theirPart.Location, theirPart.Rotation, theirPart.FlipX) : AdjacencyFlags.None);
		}
		theirWalls &= ourWallToCheck.RotateFlip(2, flipX: false);
		return ourWalls == AdjacencyFlags.None || theirWalls == AdjacencyFlags.None;
	}

	/// <summary>
	/// Returns the damage fraction for the specified external cell, which is based on the damage of the parts it is touching.
	/// </summary>
	private float CalculateDamageFraction(IntVector2 cell, byte sitCode)
	{
		if (sitCode == byte.MaxValue)
		{
			return 0f;
		}
		int cellCount = 0;
		float totalNormalizedHealth = 0f;
		if ((sitCode & 0x80) == 0)
		{
			_AddHealth(cell + new IntVector2(-1, -1));
		}
		if ((sitCode & 0x40) == 0)
		{
			_AddHealth(cell + new IntVector2(0, -1));
		}
		if ((sitCode & 0x20) == 0)
		{
			_AddHealth(cell + new IntVector2(1, -1));
		}
		if ((sitCode & 0x10) == 0)
		{
			_AddHealth(cell + new IntVector2(1, 0));
		}
		if ((sitCode & 8) == 0)
		{
			_AddHealth(cell + new IntVector2(1, 1));
		}
		if ((sitCode & 4) == 0)
		{
			_AddHealth(cell + new IntVector2(0, 1));
		}
		if ((sitCode & 2) == 0)
		{
			_AddHealth(cell + new IntVector2(-1, 1));
		}
		if ((sitCode & 1) == 0)
		{
			_AddHealth(cell + new IntVector2(-1, 0));
		}
		if (cellCount <= 0)
		{
			return 0f;
		}
		return 1f - totalNormalizedHealth / (float)cellCount;
		void _AddHealth(IntVector2 partCell)
		{
			Part part = Ship.Parts[partCell];
			if (part != null && !part.IsUnderConstruction)
			{
				totalNormalizedHealth += (float)part.Health / (float)part.Rules.MaxHealth;
				cellCount++;
			}
		}
	}
}
