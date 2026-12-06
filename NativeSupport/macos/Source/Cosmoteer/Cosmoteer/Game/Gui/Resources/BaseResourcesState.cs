using System;
using System.Collections.Generic;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// The base class for selection states that manipulate resource tiles.
/// </summary>
internal abstract class BaseResourcesState : BaseSelectionState
{
	/// <summary>
	/// Gets the rules for the resources UI.
	/// </summary>
	public ResourceGuiRules Rules => GameApp.Rules.Game.GameGui.Resources;

	/// <summary>
	/// Gets whether airlock tiles should be shown in the overlays.
	/// </summary>
	public virtual bool ShowAirlockTiles => false;

	/// <summary>
	/// Initializes a new BaseResourcesState.
	/// </summary>
	protected BaseResourcesState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public virtual void GetContextButtons(List<Widget> btns)
	{
		if (btns == null)
		{
			throw new ArgumentNullException("btns");
		}
	}

	/// <summary>
	/// Returns the resource tile that is currently underneath the player's mouse cursor, or null if there is none.
	/// </summary>
	protected T? GetTileUnderCursor<T>(Ship ship, bool typed, bool flex, bool ui, bool airlock, bool nugget) where T : class
	{
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		Part part = ship.Parts.GetPartUnderShipPoint(shipMouseLoc);
		if (part != null)
		{
			if (typed | ui)
			{
				foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllOfTypeOnPart(ResourceRules.Stackable, part))
				{
					BaseResourceStorage baseResourceStorage = storage;
					if (!(baseResourceStorage is TypedResourceGrid trg))
					{
						if (baseResourceStorage == null)
						{
							continue;
						}
					}
					else if (typed)
					{
						TypedResourceGrid.ResourceTile tile = trg.GetTileUnderShipPoint(shipMouseLoc);
						if (tile != null)
						{
							return (T)(object)tile;
						}
						continue;
					}
					if (ui)
					{
						Rect? uITileRect = storage.UITileRect;
						if (uITileRect.HasValue && uITileRect.GetValueOrDefault().Contains(in shipMouseLoc))
						{
							return (T)(object)storage;
						}
					}
				}
			}
			if (flex)
			{
				foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(part))
				{
					FlexResourceGrid.ResourceTile tile2 = frg.GetTileUnderShipPoint(shipMouseLoc);
					if (tile2 != null)
					{
						return (T)(object)tile2;
					}
				}
			}
			if (airlock)
			{
				Airlock a = Airlock.GetOnPart(part);
				if (a != null)
				{
					return (T)(object)a;
				}
			}
		}
		if (nugget)
		{
			Nugget n = Sim.PlayerInput.GetNuggetUnderCursor();
			if (n != null)
			{
				return (T)(object)n;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the resource tiles that mirror the specified tile depending on the current mirror settings.
	/// </summary>
	protected static IEnumerable<(T Tile, MirrorAxis Mirror)> GetMirroredTiles<T>(Ship ship, T unmirroredTile, bool typed, bool flex, bool ui, bool airlock) where T : class
	{
		if (!ship.Metadata.BuildMirrorEnabled)
		{
			yield break;
		}
		using TempHashSet<(T, MirrorAxis)> mirroredTiles = TempHashSet<(T, MirrorAxis)>.Alloc();
		mirroredTiles.Add((unmirroredTile, (MirrorAxis)0));
		Rect? uiTileRect = (unmirroredTile as BaseResourceStorage)?.Rules.UITileRect;
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0)
		{
			using TempList<(T, MirrorAxis)> tilesToMirror = TempList<(T, MirrorAxis)>.Alloc(mirroredTiles);
			foreach (var item in tilesToMirror)
			{
				T tile = item.Item1;
				MirrorAxis axis = item.Item2;
				IntVector2? intVector = _GetCell(tile);
				if (intVector.HasValue)
				{
					IntVector2 cell = intVector.GetValueOrDefault();
					IntVector2 cellX = Ship.MirrorCellX(cell, ship.Metadata.GetBuildCenterlineX());
					MirrorAxis newAxis = axis | MirrorAxis.Vertical;
					T tileX = _GetTile(cellX, newAxis);
					if (tileX != null)
					{
						yield return (Tile: tileX, Mirror: newAxis);
					}
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0)
		{
			using TempList<(T, MirrorAxis)> tilesToMirror = TempList<(T, MirrorAxis)>.Alloc(mirroredTiles);
			foreach (var item2 in tilesToMirror)
			{
				T tile2 = item2.Item1;
				MirrorAxis axis2 = item2.Item2;
				IntVector2? intVector = _GetCell(tile2);
				if (intVector.HasValue)
				{
					IntVector2 cell2 = intVector.GetValueOrDefault();
					IntVector2 cellY = Ship.MirrorCellY(cell2, ship.Metadata.GetBuildCenterlineY());
					MirrorAxis newAxis2 = axis2 | MirrorAxis.Horizontal;
					T tileY = _GetTile(cellY, newAxis2);
					if (tileY != null)
					{
						yield return (Tile: tileY, Mirror: newAxis2);
					}
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0)
		{
			using TempList<(T, MirrorAxis)> tilesToMirror = TempList<(T, MirrorAxis)>.Alloc(mirroredTiles);
			foreach (var item3 in tilesToMirror)
			{
				T tile3 = item3.Item1;
				MirrorAxis axis3 = item3.Item2;
				IntVector2? intVector = _GetCell(tile3);
				if (intVector.HasValue)
				{
					IntVector2 cell3 = intVector.GetValueOrDefault();
					IntVector2 cellNESW = Ship.MirrorCellNESW(cell3, ship.Metadata.GetBuildCenterlineNESW());
					MirrorAxis newAxis3 = axis3 | MirrorAxis.DiagonalNESW;
					T tileNESW = _GetTile(cellNESW, newAxis3);
					if (tileNESW != null)
					{
						yield return (Tile: tileNESW, Mirror: newAxis3);
					}
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) == 0)
		{
			yield break;
		}
		using TempList<(T, MirrorAxis)> nwseTiles = TempList<(T, MirrorAxis)>.Alloc(mirroredTiles);
		foreach (var item4 in nwseTiles)
		{
			T tile4 = item4.Item1;
			MirrorAxis axis4 = item4.Item2;
			IntVector2? intVector = _GetCell(tile4);
			if (intVector.HasValue)
			{
				IntVector2 cell4 = intVector.GetValueOrDefault();
				IntVector2 cellNWSE = Ship.MirrorCellNWSE(cell4, ship.Metadata.GetBuildCenterlineNWSE());
				MirrorAxis newAxis4 = axis4 | MirrorAxis.DiagonalNWSE;
				T tileNWSE = _GetTile(cellNWSE, newAxis4);
				if (tileNWSE != null)
				{
					yield return (Tile: tileNWSE, Mirror: newAxis4);
				}
			}
		}

		T? _GetTile(IntVector2 mirroredCell, MirrorAxis item)
		{
			Part mirroredPart = ship.Parts[mirroredCell];
			if (mirroredPart == null)
			{
				return null;
			}
			if (typed | ui)
			{
				foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllOfTypeOnPart(ResourceRules.Stackable, mirroredPart))
				{
					BaseResourceStorage baseResourceStorage = storage;
					if (!(baseResourceStorage is TypedResourceGrid trg))
					{
						if (baseResourceStorage == null)
						{
							continue;
						}
					}
					else if (typed && !uiTileRect.HasValue)
					{
						T mirroredTile = (T)(object)trg.GetShipCellTile(mirroredCell);
						if (mirroredTile != null && mirroredTiles.Add((mirroredTile, item)))
						{
							return mirroredTile;
						}
						continue;
					}
					if (ui && uiTileRect.HasValue)
					{
						Rect? uITileRect = storage.Rules.UITileRect;
						Rect? rect = uiTileRect;
						if (uITileRect.HasValue == rect.HasValue && (!uITileRect.HasValue || uITileRect.GetValueOrDefault() == rect.GetValueOrDefault()) && mirroredTiles.Add(((T)(object)storage, item)))
						{
							return (T)(object)storage;
						}
					}
				}
			}
			if (flex)
			{
				foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(mirroredPart))
				{
					T mirroredTile2 = (T)(object)frg.GetShipCellTile(mirroredCell);
					if (mirroredTile2 != null && mirroredTiles.Add((mirroredTile2, item)))
					{
						return mirroredTile2;
					}
				}
			}
			if (airlock)
			{
				T mirroredTile3 = (T)(object)Airlock.GetOnPart(mirroredPart);
				if (mirroredTile3 != null && mirroredTiles.Add((mirroredTile3, item)))
				{
					return mirroredTile3;
				}
			}
			return null;
		}

		static IntVector2? _GetCell(T val)
		{
			return (val as IResourceSource)?.TileRect?.Location ?? (val as IResourceSink)?.TileRect?.Location;
		}
	}
}
