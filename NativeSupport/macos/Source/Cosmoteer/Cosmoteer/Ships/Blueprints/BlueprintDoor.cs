using System;
using Cosmoteer.Game;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// A single door on a ship's blueprints.
/// </summary>
internal class BlueprintDoor : CommonBaseDoor, BlueprintDoorsManager.IBlueprintDoorMembers
{
	private ManagedShipQuad? _validQuad;

	private ManagedShipQuad? _invalidQuad;

	private bool _graphicsCreated;

	/// <summary>
	/// This property will be set after calling UpdateValidity on BlueprintPartsManager.
	/// It tells whether the blueprint part is currently valid.
	/// </summary>
	public bool IsValid
	{
		get;
		private set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (value)
			{
				if (_validQuad != null)
				{
					_validQuad.Sprite = Rules.GetBlueprintAtlasSprite(Location.Orientation);
				}
				if (_invalidQuad != null)
				{
					_invalidQuad.Sprite = null;
				}
			}
			else
			{
				if (_validQuad != null)
				{
					_validQuad.Sprite = null;
				}
				if (_invalidQuad != null)
				{
					_invalidQuad.Sprite = Rules.GetBlueprintAtlasSprite(Location.Orientation);
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets the physical door matching this blueprint door, or null if there is no matching physical door.
	/// </summary>
	public Door? MatchingPhysicalDoor => Ship?.Doors.GetMatchingDoor(this);

	/// <summary>
	/// Gets the destroyed door matching this blueprint door, or null if there is no matching destroyed door.
	/// </summary>
	public DestroyedDoor? MatchingDestroyedDoor => Ship?.DestroyedDoors.GetMatchingDoor(this);

	/// <summary>
	/// Creates a new BlueprintDoor.
	/// </summary>
	public BlueprintDoor(DoorRules rules, DoorLocation loc)
		: base(rules, loc)
	{
	}

	/// <summary>
	/// Refreshes the visibility of this blueprint door's graphics given the specified mode.
	/// Must be called at least once before any blueprints will be rendered.
	/// </summary>
	public void RefreshVisibility(BlueprintGraphicsMode mode)
	{
		bool visible = GetIsVisible(mode);
		if (visible && !_graphicsCreated)
		{
			CreateGraphics();
			_graphicsCreated = true;
		}
		else if (!visible && _graphicsCreated)
		{
			DestroyGraphics();
			_graphicsCreated = false;
		}
	}

	/// <summary>
	/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to update the IsValid property.
	/// </summary>
	void BlueprintDoorsManager.IBlueprintDoorMembers.UpdateValidity(Ship ship)
	{
		BlueprintPart part1 = ship.BlueprintParts[Location.Cell];
		BlueprintPart part2 = ship.BlueprintParts[Location.OppositeCell];
		int isValid;
		if (Rules.IsBuildable && _CheckAllowsDoorBetween() && _CheckMaxDoors())
		{
			GameRoot? game = ship.Game;
			isValid = ((game == null || !game.Mode.IsDoorLocked(Rules, _HasExistingDoor(), _HasDestroyedDoor(), out ITextProvider _)) ? 1 : 0);
		}
		else
		{
			isValid = 0;
		}
		IsValid = (byte)isValid != 0;
		bool _CheckAllowsDoorBetween()
		{
			return PartRules.AllowsDoorBetween(Location, part1?.Rules, part1?.Location ?? IntVector2.Zero, part1?.Rotation ?? 0, part1?.FlipX ?? false, part2?.Rules, part2?.Location ?? IntVector2.Zero, part2?.Rotation ?? 0, part2?.FlipX ?? false);
		}
		bool _CheckMaxDoors()
		{
			if (part1 != null && ship.BlueprintDoors.CountBordering(part1) > part1.Rules.MaxDoors)
			{
				return false;
			}
			if (part2 != null && ship.BlueprintDoors.CountBordering(part2) > part2.Rules.MaxDoors)
			{
				return false;
			}
			return true;
		}
		bool _HasDestroyedDoor()
		{
			return ship.DestroyedDoors.GetExactDoor(Rules, Location) != null;
		}
		bool _HasExistingDoor()
		{
			return ship.Doors.GetExactDoor(Rules, Location) != null;
		}
	}

	/// <summary>
	/// Sets this door to valid.
	/// </summary>
	void BlueprintDoorsManager.IBlueprintDoorMembers.ClearInvalidity()
	{
		IsValid = true;
	}

	/// <summary>
	/// Returns whether the blueprint graphics should be visible given the specified mode.
	/// </summary>
	private bool GetIsVisible(BlueprintGraphicsMode mode)
	{
		switch (mode)
		{
		case BlueprintGraphicsMode.Full:
			return true;
		case BlueprintGraphicsMode.Delta:
			if (MatchingPhysicalDoor != null || MatchingDestroyedDoor != null)
			{
				BlueprintPart blueprintPart = Ship?.BlueprintParts[Location.Cell];
				if (blueprintPart == null || blueprintPart.MatchingPhysicalPart != null)
				{
					blueprintPart = Ship?.BlueprintParts[Location.OppositeCell];
					if (blueprintPart != null)
					{
						return blueprintPart.MatchingPhysicalPart == null;
					}
					return false;
				}
			}
			return true;
		default:
			throw new ArgumentOutOfRangeException("mode", mode, null);
		}
	}

	/// <summary>
	/// Called when this door is attached to a ship.
	/// </summary>
	protected sealed override void OnAttached()
	{
		if (Ship.OptionalBlueprintRenderer != null && Sim != null)
		{
			RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
		}
	}

	/// <summary>
	/// Called when this door is about to be detached from a ship.
	/// </summary>
	protected sealed override void OnDetaching()
	{
		if (_graphicsCreated)
		{
			DestroyGraphics();
			_graphicsCreated = false;
		}
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be created.
	/// </summary>
	private void CreateGraphics()
	{
		float shipScale = Ship.WorldUniformScale;
		_validQuad = new ManagedShipQuad(Ship.BlueprintRenderer.DoorQuads, IsValid ? Rules.GetBlueprintAtlasSprite(Location.Orientation) : null, 0, flipU: false, Location.Center, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Ship.Root?.Clock);
		_invalidQuad = new ManagedShipQuad(Ship.BlueprintRenderer.InvalidDoorQuads, IsValid ? null : Rules.GetBlueprintAtlasSprite(Location.Orientation), 0, flipU: false, Location.Center, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Ship.Root?.Clock);
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be destroyed.
	/// </summary>
	private void DestroyGraphics()
	{
		_validQuad.Sprite = null;
		_validQuad = null;
		_invalidQuad.Sprite = null;
		_invalidQuad = null;
	}
}
