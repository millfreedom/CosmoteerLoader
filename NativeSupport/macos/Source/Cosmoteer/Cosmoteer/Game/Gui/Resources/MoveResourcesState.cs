using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Allows the player to manually move resources between storage tiles.
/// </summary>
internal class MoveResourcesState : BaseResourcesState
{
	private readonly ImageButton _ejectBtn;

	private IResourceSource? _selectedTile;

	private int _quantity;

	private bool _initialClick;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => false;

	/// <summary>
	/// Gets whether airlock tiles should be shown in the overlays.
	/// </summary>
	public override bool ShowAirlockTiles
	{
		get
		{
			if (_selectedTile != null)
			{
				return !(_selectedTile is Nugget);
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new MoveResourcesState.
	/// </summary>
	public MoveResourcesState(GameRoot game)
		: base(game)
	{
		_ejectBtn = new ImageButton(Rules.EjectResourcesSprite);
		_ejectBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_ejectBtn.Size = new Vector2(50f, 50f);
		_ejectBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/EjectResourcesTip");
		_ejectBtn.Hotkey = Inputs.Resources.Eject;
		_ejectBtn.Clicked += OnEjectClicked;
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
		CullSelectedTile(ship);
		Game.Cursor = ((_selectedTile != null) ? Rules.MoveResourcesPutDownCursor : Rules.MoveResourcesPickUpCursor);
		if (Inputs.Game.UseTool.WasPressed || (_selectedTile != null && _initialClick && Inputs.Game.UseTool.WasReleased))
		{
			if (_selectedTile == null)
			{
				IResourceSource hovered = GetTileUnderCursor<IResourceSource>(ship, typed: true, flex: true, ui: true, airlock: false, nugget: true);
				if (hovered != null && IsValidPickUpTile(ship, hovered, null, out var remainingResources))
				{
					_selectedTile = hovered;
					_quantity = Mathx.Min(GetDesiredQuantity(), remainingResources);
					App.Audio.Play(Rules.PickUpResourcesSound, AudioGroups.Interface);
					_initialClick = true;
				}
			}
			else
			{
				IResourceSink hovered2 = GetTileUnderCursor<IResourceSink>(ship, typed: true, flex: true, ui: true, airlock: true, nugget: false);
				if (hovered2 == _selectedTile && !_initialClick)
				{
					if (IsValidPickUpTile(ship, _selectedTile, null, out var remainingResources2))
					{
						_quantity = Mathx.Min(_quantity + GetDesiredQuantity(), remainingResources2);
						App.Audio.Play(Rules.PickUpResourcesSound, AudioGroups.Interface);
					}
				}
				else
				{
					using TempDictionary<MirrorAxis, IResourceSource> mirroredSources = TempDictionary<MirrorAxis, IResourceSource>.Alloc();
					foreach (var (mirrored, axis) in BaseResourcesState.GetMirroredTiles(ship, _selectedTile, typed: true, flex: true, ui: true, airlock: false))
					{
						if (IsValidPickUpTile(ship, mirrored, _selectedTile))
						{
							mirroredSources.Add(axis, mirrored);
						}
					}
					if (hovered2 != null && IsValidPutDownTile(hovered2, _selectedTile, out var remainingCapacity))
					{
						int quantity = Mathx.Min(GetDesiredQuantity(), Mathx.Min(_quantity, remainingCapacity));
						_quantity -= quantity;
						_DoMove(_selectedTile, hovered2, quantity);
						foreach (var (mirrored2, axis2) in BaseResourcesState.GetMirroredTiles(ship, hovered2, typed: true, flex: true, ui: true, airlock: true))
						{
							if (mirroredSources.TryGetValue(axis2, out var mirroredSource) && IsValidPutDownTile(mirrored2, mirroredSource, out var mirroredRemainingCapacity))
							{
								_DoMove(mirroredSource, mirrored2, Mathx.Min(quantity, mirroredRemainingCapacity));
							}
						}
						if (_quantity <= 0)
						{
							_selectedTile = null;
						}
						App.Audio.Play(Rules.PutDownResourcesSound, AudioGroups.Interface);
					}
				}
			}
		}
		else if (Inputs.General.UIAltClick.WasReleased)
		{
			_selectedTile = null;
		}
		if (!Inputs.Game.UseTool)
		{
			_initialClick = false;
		}
		void _DoMove(IResourceSource source, IResourceSink sink, int amount)
		{
			CommandID jobID = MPMoveResourcesInput.GetJobOwner(source, sink, Game.LocalPlayerIndex).Jobs.AllocLocalJobID();
			Game.NetManager.EnqueueInput(new MPMoveResourcesInput(source, sink, amount, jobID, sticky: true));
			if (source.SortPriority == 262144 && sink.GetSortPriority(externalDelivery: false, MPValueType.Displayed) < 262144)
			{
				ResourceConsumer consumer = (source as BaseResourceStorage)?.Consumer ?? (source as TypedResourceGrid.ResourceTile)?.Grid.Consumer;
				if (consumer != null && consumer.Rules.HasConsumptionToggle)
				{
					using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(ship);
					rui.SetResourceConsumptionEnabled(consumer, enabled: false);
					ship.ResourcesHistory.RegisterUpdate(rui);
					Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
					ship.Metadata.HasUnsavedChanges = true;
				}
			}
			if (source.SortPriority > sink.GetSortPriority(externalDelivery: false, MPValueType.Displayed))
			{
				BaseResourceStorage storage = (sink as BaseResourceStorage) ?? (sink as TypedResourceGrid.ResourceTile)?.Grid;
				if (storage != null && storage.Rules.HasSupplyToggle)
				{
					using (ResourcesUpdateInfo rui2 = ResourcesUpdateInfo.Alloc(ship))
					{
						rui2.SetResourceSupplyEnabled(storage, enabled: false);
						ship.ResourcesHistory.RegisterUpdate(rui2);
						Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui2));
						ship.Metadata.HasUnsavedChanges = true;
					}
				}
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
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
		CullSelectedTile(ship);
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			if (_selectedTile == null)
			{
				if (Game.Gui.Reacted)
				{
					return;
				}
				IResourceSource tile = GetTileUnderCursor<IResourceSource>(ship, typed: true, flex: true, ui: true, airlock: false, nugget: true);
				if (tile == null || !IsValidPickUpTile(ship, tile, null))
				{
					return;
				}
				_DrawSourceHoverSprite(tile, Rules.MoveResourcesTileHoverPickUpSprite);
				if (tile is IGameObjectToolTip tt)
				{
					Game.Gui.SetGameObjectForToolTip(tt);
				}
				foreach (var mirroredTile in BaseResourcesState.GetMirroredTiles(ship, tile, typed: true, flex: true, ui: true, airlock: false))
				{
					IResourceSource mirrored = mirroredTile.Tile;
					if (IsValidPickUpTile(ship, mirrored, tile))
					{
						_DrawSourceHoverSprite(mirrored, Rules.MoveResourcesTileHoverPickUpSprite);
					}
				}
				Game.Gui.PlayerResourcesDisplay.ShowResource(tile.ResourceType);
				return;
			}
			using TempDictionary<MirrorAxis, IResourceSource> mirroredSources = TempDictionary<MirrorAxis, IResourceSource>.Alloc();
			_DrawSourceHoverSprite(_selectedTile, Rules.MoveResourcesTileHoverPutDownSprite);
			foreach (var (mirrored2, axis) in BaseResourcesState.GetMirroredTiles(ship, _selectedTile, typed: true, flex: true, ui: true, airlock: false))
			{
				if (IsValidPickUpTile(ship, mirrored2, _selectedTile))
				{
					_DrawSourceHoverSprite(mirrored2, Rules.MoveResourcesTileHoverPutDownSprite);
					mirroredSources.Add(axis, mirrored2);
				}
			}
			if (Game.Gui.Reacted)
			{
				return;
			}
			IResourceSink hovered = GetTileUnderCursor<IResourceSink>(ship, typed: true, flex: true, ui: true, airlock: true, nugget: false);
			if (hovered != null && IsValidPutDownTile(hovered, _selectedTile))
			{
				_DrawSinkHoverSprite(hovered, Rules.MoveResourcesTileHoverPutDownSprite);
				_DrawLine(_selectedTile.GetVisualLocationOnShip(ship), hovered.GetVisualLocationOnShip(ship, _selectedTile));
				foreach (var (mirrored3, axis2) in BaseResourcesState.GetMirroredTiles(ship, hovered, typed: true, flex: true, ui: true, airlock: true))
				{
					if (mirroredSources.TryGetValue(axis2, out var mirroredSource) && IsValidPutDownTile(mirrored3, mirroredSource))
					{
						_DrawSinkHoverSprite(mirrored3, Rules.MoveResourcesTileHoverPutDownSprite);
						_DrawLine(mirroredSource.GetVisualLocationOnShip(ship), mirrored3.GetVisualLocationOnShip(ship, mirroredSource));
					}
				}
			}
			else
			{
				Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
				_DrawLine(_selectedTile.GetVisualLocationOnShip(ship), shipMouseLoc);
			}
			BaseSelectionState.DrawTextUnderCursor($"<good>{_quantity}</good>", background: false);
			Game.Gui.PlayerResourcesDisplay.ShowResource(_selectedTile.ResourceType);
		}
		void _DrawLine(Vector2 sourceLoc, Vector2 sinkLoc)
		{
			Rules.MoveResourcesCursorLine.Draw(sinkLoc, sourceLoc, Color.White, 1f, (float)App.Clock.Time * Rules.MoveResourcesCursorLineSpeed);
		}
		void _DrawSinkHoverSprite(IResourceSink resourceSink, ISprite sprite)
		{
			Rect r = Rect.CenteredOn(resourceSink.GetVisualLocationOnShip(ship, null), sprite.Size);
			App.Graphics.SetToMaterial(sprite);
			App.Graphics.Draw<Quad>(new Quad(r, sprite));
		}
		void _DrawSourceHoverSprite(IResourceSource resourceSource, ISprite sprite)
		{
			Rect r = Rect.CenteredOn(resourceSource.GetVisualLocationOnShip(ship), sprite.Size);
			App.Graphics.SetToMaterial(sprite);
			App.Graphics.Draw<Quad>(new Quad(r, sprite));
		}
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		if (_selectedTile != null && !(_selectedTile is Nugget))
		{
			_ejectBtn.SelfInputActive = _HasAirlocks();
			_ejectBtn.ImageSprite.Shader = (_ejectBtn.SelfInputActive ? Rules.ClearSupplyTargetsIcon.Shader : WidgetRules.Instance.DisabledIconShader);
			btns.Add(_ejectBtn);
		}
		static bool _HasAirlockFor(IResourceSource tile)
		{
			return Airlock.HasContiguousWith(tile.Part, tile.TileRect.Value.Location);
		}
		bool _HasAirlocks()
		{
			if (_HasAirlockFor(_selectedTile))
			{
				return true;
			}
			foreach (var mirroredTile in BaseResourcesState.GetMirroredTiles(_selectedTile.Ship, _selectedTile, typed: true, flex: true, ui: true, airlock: false))
			{
				IResourceSource mirror = mirroredTile.Tile;
				if (IsValidPickUpTile(_selectedTile.Ship, mirror, _selectedTile) && _HasAirlockFor(mirror))
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Will be called when this selection state should be reset.
	/// </summary>
	/// <returns>
	/// True if there was anything to reset.
	/// </returns>
	public override bool TryReset()
	{
		if (_selectedTile != null)
		{
			_selectedTile = null;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_selectedTile = null;
	}

	/// <summary>
	/// Removes the selected tile if it is longer valid.
	/// </summary>
	private void CullSelectedTile(Ship ship)
	{
		if (_selectedTile != null)
		{
			if (!IsValidPickUpTile(ship, _selectedTile, null, out var remainingResources))
			{
				_selectedTile = null;
				_quantity = 0;
			}
			else
			{
				_quantity = Mathx.Min(_quantity, remainingResources);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified tile is valid for picking up resources.
	/// </summary>
	private static bool IsValidPickUpTile(Ship ship, IResourceSource tile, IResourceSource? selectedTile)
	{
		int remainingResources;
		return IsValidPickUpTile(ship, tile, selectedTile, out remainingResources);
	}

	/// <summary>
	/// Returns whether the specified tile is valid for picking up resources.
	/// </summary>
	private static bool IsValidPickUpTile(Ship ship, IResourceSource tile, IResourceSource? selectedTile, out int remainingResources)
	{
		remainingResources = tile.Resources - ship.Resources.GetAnticipatedPickUp(tile, MPValueType.Displayed);
		if (remainingResources <= 0)
		{
			return false;
		}
		if (selectedTile != null && tile != selectedTile && tile.ResourceType != selectedTile.ResourceType)
		{
			return false;
		}
		if (tile is Nugget n)
		{
			if (ship.DetWorldBoundingCircle.DistanceTo(n.DetWorldLocation) >= GameApp.Rules.Crew.LoseHomeShipWarningDistance)
			{
				return false;
			}
		}
		else if (tile.Ship != ship)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified tile is valid for depositing resources, and outputs the IResourceSink implementation of that tile if so.
	/// </summary>
	private static bool IsValidPutDownTile(IResourceSink tile, IResourceSource source)
	{
		int remainingCapacity;
		return IsValidPutDownTile(tile, source, out remainingCapacity);
	}

	/// <summary>
	/// Returns whether the specified tile is valid for depositing resources, and outputs the IResourceSink implementation of that tile if so.
	/// </summary>
	private static bool IsValidPutDownTile(IResourceSink tile, IResourceSource source, out int remainingCapacity)
	{
		remainingCapacity = 0;
		if (tile == source)
		{
			return false;
		}
		if (tile is Airlock && source is Nugget)
		{
			return false;
		}
		ID<ResourceRules>? receivableType = tile.GetManualReceivableResourceType(MPValueType.Displayed);
		if (receivableType != default(ID<ResourceRules>) && receivableType != (ID<ResourceRules>?)source.ResourceType)
		{
			return false;
		}
		int anticipatedDelivery = tile.Ship.Resources.GetAnticipatedDelivery(tile, MPValueType.Displayed);
		remainingCapacity = tile.GetRemainingCapacity(source.ResourceType, allowPreferredTypeMismatch: true) - anticipatedDelivery;
		if (remainingCapacity <= 0)
		{
			return false;
		}
		if (!source.IsSinkReachable(tile, allowDifferentShips: true, allowAirlockTraversal: true))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the number of resources that the player desires to pick up or put down.
	/// </summary>
	private static int GetDesiredQuantity()
	{
		if ((bool)Inputs.Resources.Move1)
		{
			return 1;
		}
		if ((bool)Inputs.Resources.Move5)
		{
			return 5;
		}
		return 32767;
	}

	/// <summary>
	/// Called when the user clicks to eject all of the selected resources out the airlock.
	/// </summary>
	private void OnEjectClicked(object? sender, EventArgs e)
	{
		if (_selectedTile == null)
		{
			return;
		}
		_EjectTile(_selectedTile);
		foreach (var mirroredTile in BaseResourcesState.GetMirroredTiles(_selectedTile.Ship, _selectedTile, typed: true, flex: true, ui: true, airlock: false))
		{
			IResourceSource mirror = mirroredTile.Tile;
			if (IsValidPickUpTile(_selectedTile.Ship, mirror, _selectedTile))
			{
				_EjectTile(mirror);
			}
		}
		void _EjectTile(IResourceSource tile)
		{
			Airlock a = Airlock.GetNearestContiguousWith(tile.Ship, tile.TileRect.Value.Location);
			if (a != null)
			{
				Game.NetManager.EnqueueInput(new MPMoveResourcesInput(tile, a, tile.Resources, tile.Ship.Jobs.AllocLocalJobID()));
			}
		}
	}
}
