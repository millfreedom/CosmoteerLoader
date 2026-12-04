using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Allows the player to set the preferred type of a flex resource tile to a given resource type.
/// </summary>
internal class SetResourceTileTypeState : BaseResourcesState
{
	/// <summary>
	/// Gets the type of resource that this state will set, or null if it will clear that type.
	/// </summary>
	public ID<ResourceRules>? ResourceType { get; }

	/// <summary>
	/// Creates a new SetResourceTileTypeState for the specified resource type.
	/// </summary>
	public SetResourceTileTypeState(GameRoot game, ID<ResourceRules>? resourceType)
		: base(game)
	{
		ResourceType = resourceType;
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (ConsumptionToggleButton.IsMouseOverAny || SupplyToggleButton.IsMouseOverAny)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		ID<ResourceRules>? resourceType = GetActiveResourceType();
		Game.Cursor = (resourceType.HasValue ? Rules.SetResourceTypeCursor : Rules.ClearResourceTypeCursor);
		if (!Inputs.Game.UseTool)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(ship);
		using TempList<FlexResourceGrid.ResourceTile> tiles = TempList<FlexResourceGrid.ResourceTile>.Alloc();
		GetActionableFlexTiles(tiles, ship);
		foreach (FlexResourceGrid.ResourceTile tile in tiles)
		{
			if (resourceType != tile.PreferredResourceType.Displayed)
			{
				rui.SetTileType(tile, resourceType);
			}
		}
		if (rui.HasModifications)
		{
			ship.ResourcesHistory.RegisterUpdate(rui);
			Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
			ship.Metadata.HasUnsavedChanges = true;
			App.Audio.Play(resourceType.HasValue ? Rules.SetResourceTypeSound : Rules.ClearResourceTypeSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (Game.Gui.Reacted || ConsumptionToggleButton.IsMouseOverAny || SupplyToggleButton.IsMouseOverAny)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		ID<ResourceRules>? resourceType = GetActiveResourceType();
		ResourceRules resourceRules = resourceType?.GetResourceRules();
		using TempList<FlexResourceGrid.ResourceTile> tiles = TempList<FlexResourceGrid.ResourceTile>.Alloc();
		GetActionableFlexTiles(tiles, ship, (FlexResourceGrid.ResourceTile t) => resourceType.HasValue || t.PreferredResourceType.Displayed.HasValue);
		int totalCost = 0;
		foreach (FlexResourceGrid.ResourceTile tile in tiles)
		{
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				ISprite sprite = (resourceType.HasValue ? Rules.SetResourceTypeTileHoverSprite : Rules.ClearResourceTypeTileHoverSprite);
				Rect r = Rect.CenteredOn(tile.Center, sprite.Size);
				App.Graphics.SetToMaterial(sprite);
				App.Graphics.Draw<Quad>(new Quad(r, sprite));
			}
			if (resourceRules != null)
			{
				totalCost += Sim.Mode.GetSpawnedFlexResourceCost(resourceRules);
			}
			ID<ResourceRules>? displayed = tile.PreferredResourceType.Displayed;
			if (displayed.HasValue)
			{
				ID<ResourceRules> preferredType = displayed.GetValueOrDefault();
				totalCost -= Sim.Mode.GetSpawnedFlexResourceCost(preferredType.GetResourceRules());
			}
		}
		if (resourceType.HasValue)
		{
			ResourceRules rr = resourceType.Value.GetResourceRules();
			if (rr.Overlay != null)
			{
				using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
				{
					Vector2 offset = new Vector2(16f, 8f) * GuiRoot.GlobalUIScale;
					Vector2 size = new Vector2(32f, 32f) * GuiRoot.GlobalUIScale;
					Rect r2 = new Rect((Vector2)App.Mouse.Location + offset, in size);
					Quad quad = new Quad(r2, rr.Overlay);
					quad.MultiplyColor(Rules.TileTypeOverlayCursorColor);
					App.Graphics.SetToMaterial(rr.Overlay);
					App.Graphics.Draw(in quad);
				}
			}
		}
		if (totalCost != 0)
		{
			using (ShipCost sc = ShipCost.Alloc(totalCost))
			{
				DrawCostTextUnderCursor(sc, ship);
				return;
			}
		}
	}

	/// <summary>
	/// Returns all of the tiles that should be modified if the player clicks the mouse button.
	/// </summary>
	private void GetActionableFlexTiles(List<FlexResourceGrid.ResourceTile> tiles, Ship ship, Predicate<FlexResourceGrid.ResourceTile>? condition = null)
	{
		FlexResourceGrid.ResourceTile underCursor = GetTileUnderCursor<FlexResourceGrid.ResourceTile>(ship, typed: false, flex: true, ui: false, airlock: false, nugget: false);
		if (underCursor == null)
		{
			return;
		}
		if ((bool)Inputs.Resources.SetAllToolMode)
		{
			foreach (FlexResourceGrid.ResourceTile tile in underCursor.Grid)
			{
				_AddTile(tile);
			}
			return;
		}
		if ((bool)Inputs.Resources.SetAllSameToolMode)
		{
			foreach (FlexResourceGrid.ResourceTile tile2 in underCursor.Grid)
			{
				if (tile2.PreferredResourceType.Displayed == underCursor.PreferredResourceType.Displayed)
				{
					_AddTile(tile2);
				}
			}
			return;
		}
		_AddTile(underCursor);
		void _AddTile(FlexResourceGrid.ResourceTile t)
		{
			if (condition != null && !condition(t))
			{
				return;
			}
			if (!tiles.Contains(t))
			{
				tiles.Add(t);
			}
			foreach (var mirrored in BaseResourcesState.GetMirroredTiles(ship, t, typed: false, flex: true, ui: false, airlock: false))
			{
				if (!tiles.Contains(mirrored.Tile) && (condition == null || condition(mirrored.Tile)))
				{
					tiles.Add(mirrored.Tile);
				}
			}
		}
	}

	/// <summary>
	/// Returns the current resource type to set or unset.
	/// </summary>
	private ID<ResourceRules>? GetActiveResourceType()
	{
		if ((bool)Inputs.Resources.ClearToolMode)
		{
			return null;
		}
		return ResourceType;
	}
}
