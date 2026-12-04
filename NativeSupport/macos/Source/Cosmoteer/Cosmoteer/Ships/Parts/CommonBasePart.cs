using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Performance;
using Halfling.Random;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// The base class common to both Part and BlueprintPart.
/// </summary>
internal abstract class CommonBasePart : CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers, IGameObjectToolTip
{
	protected SparseEventManager _events;

	private readonly int _rotFlip;

	private bool _selfActive;

	private static readonly SparseEventKey E_ADJ_PART_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_ADJ_PART_REMOVED = new SparseEventKey();

	private static readonly SparseEventKey E_ACTIVATED = new SparseEventKey();

	private static readonly SparseEventKey E_DEACTIVATED = new SparseEventKey();

	private Ship? p_ship;

	/// <summary>
	/// Gets the rules for the particular kind of part this is.
	/// </summary>
	public PartRules Rules { get; }

	/// <summary>
	/// Gets the ship that contains this part.
	/// </summary>
	public Ship? Ship => p_ship;

	/// <summary>
	/// Sets the ship that contains this part.
	/// </summary>
	Ship? CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers.Ship
	{
		set
		{
			if (value == p_ship)
			{
				return;
			}
			if (p_ship != null)
			{
				if (_selfActive)
				{
					_selfActive = false;
					if (p_ship.IsActive)
					{
						_events.Get<Action<CommonBasePart>>(E_DEACTIVATED)?.Invoke(this);
					}
				}
				OnDetaching(out var processComponentModifications);
				Ship ship = p_ship;
				p_ship = null;
				OnDetached(ship, processComponentModifications);
			}
			if (value != null)
			{
				OnAttaching(value, out var processComponentModifications2);
				p_ship = value;
				OnAttached(processComponentModifications2);
				_selfActive = true;
				if (p_ship.IsActive)
				{
					_events.Get<Action<CommonBasePart>>(E_ACTIVATED)?.Invoke(this);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this part is currently active, which is true if it is attached to an active ship.
	/// </summary>
	[MemberNotNullWhen(true, new string[] { "Ship", "Sim" })]
	public bool IsActive
	{
		[MemberNotNullWhen(true, new string[] { "Ship", "Sim" })]
		get
		{
			if (_selfActive)
			{
				return Ship?.IsActive ?? false;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the SimRoot that contains this part.
	/// </summary>
	public SimRoot? Sim => Ship?.Sim;

	/// <summary>
	/// Gets the GameRoot that contains this part.
	/// </summary>
	public GameRoot? Game => Ship?.Game;

	/// <summary>
	/// Gets the ship's random number generator.
	/// </summary>
	/// <exception cref="T:System.Exception"></exception>
	public Rand Rand => Ship?.Rand ?? throw new Exception("Not attached to a ship.");

	/// <summary>
	/// Gets the location of this part's upper-left cell.
	/// </summary>
	public IntVector2 Location { get; protected set; }

	/// <summary>
	/// Gets the rotation of this part in 90-degree units.
	/// </summary>
	public int Rotation => _rotFlip & 3;

	/// <summary>
	/// Gets whether this part is flipped on the X axis.
	/// (Flipping happens before rotation.)
	/// </summary>
	public bool FlipX => (_rotFlip & 4) != 0;

	/// <summary>
	/// Gets the direction of this part.
	/// (Note that this does not taking flipping into consideration.)
	/// </summary>
	public Direction Direction => new Direction((float)Rotation * ((float)Math.PI / 2f));

	/// <summary>
	/// Gets the world-relative direction of this part.
	/// (Note that this does not taking flipping into consideration.)
	/// </summary>
	public Direction WorldDirection => Ship.TransformRotationToWorld(Direction);

	/// <summary>
	/// Gets the size of this part given its rules and rotation.
	/// </summary>
	public IntVector2 Size => Rules.GetSize(Rotation);

	/// <summary>
	/// Gets the size of this part in world-relative dimensions.
	/// </summary>
	public Vector2 WorldSize => (Vector2)Size * Rules.ShipRules.ShipScale;

	/// <summary>
	/// Gets the physical size of this part given its rules and rotation.
	/// </summary>
	public IntVector2 PhysicalSize => Rules.GetPhysicalSize(Rotation);

	/// <summary>
	/// Gets the physical size of this part in world-relative dimensions.
	/// </summary>
	public Vector2 WorldPhysicalSize => (Vector2)PhysicalSize * Rules.ShipRules.ShipScale;

	/// <summary>
	/// Returns the mass of this individual part.
	/// </summary>
	public float Mass
	{
		get
		{
			Vector2 worldPhysicalSize = WorldPhysicalSize;
			float worldArea = worldPhysicalSize.X * worldPhysicalSize.Y;
			return worldArea * Rules.Density;
		}
	}

	/// <summary>
	/// Gets the ship-relative rectangle bounding this part.
	/// </summary>
	public IntRect Rect => Rules.GetRect(Location, Rotation);

	/// <summary>
	/// Returns the ship-relative rectangle around the physical portion of this part.
	/// </summary>
	public IntRect PhysicalRect => Rules.GetPhysicalRect(Location, Rotation, FlipX);

	/// <summary>
	/// Gets this part's ship-relative center.
	/// </summary>
	public Vector2 LocalCenter => ((Rect)Rect).Center;

	/// <summary>
	/// Gets this part's ship-relative center of its physical rect.
	/// </summary>
	public Vector2 LocalPhysicalCenter => ((Rect)PhysicalRect).Center;

	/// <summary>
	/// Gets this part's world-relative center.
	/// </summary>
	public Vector2 WorldCenter => Ship.TransformPointToWorld(LocalCenter);

	/// <summary>
	/// Gets this part's deterministic world-relative center.
	/// </summary>
	public Vector2 DetWorldCenter => Ship.DetTransformPointToWorld(LocalCenter);

	/// <summary>
	/// Gets this part's world-relative center of its physical rect.
	/// </summary>
	public Vector2 WorldPhysicalCenter => Ship.TransformPointToWorld(LocalPhysicalCenter);

	/// <summary>
	/// Gets this part's deterministic world-relative center of its physical rect.
	/// </summary>
	public Vector2 DetWorldPhysicalCenter => Ship.DetTransformPointToWorld(LocalPhysicalCenter);

	/// <summary>
	/// Gets the text to display on the tool-tip.
	/// </summary>
	ITextProvider IGameObjectToolTip.ToolTipText => Rules.ToolTipText;

	/// <summary>
	/// Gets the text to display on the secondary tool-tip, if any.
	/// </summary>
	ITextProvider? IGameObjectToolTip.SecondaryToolTipText => Rules.GetSecondaryTooltipText();

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect IGameObjectToolTip.WorldRect => Ship.TransformShapeToWorld((RotRect)Rect);

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IGameObjectToolTip.IsValid => Game != null;

	/// <summary>
	/// Invoked when a part has been added adjacent to this part.
	/// </summary>
	public event Action<CommonBasePart>? AdjacentPartAdded
	{
		add
		{
			_events.Add(E_ADJ_PART_ADDED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ADJ_PART_ADDED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a part adjacent to this part has been removed.
	/// </summary>
	public event Action<CommonBasePart>? AdjacentPartRemoved
	{
		add
		{
			_events.Add(E_ADJ_PART_REMOVED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ADJ_PART_REMOVED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a part has been activated.
	/// </summary>
	public event Action<CommonBasePart>? Activated
	{
		add
		{
			_events.Add(E_ACTIVATED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ACTIVATED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a part has been deactivated.
	/// </summary>
	public event Action<CommonBasePart>? Deactivated
	{
		add
		{
			_events.Add(E_DEACTIVATED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DEACTIVATED, value, (Action<CommonBasePart>? cur, Action<CommonBasePart> h) => (Action<CommonBasePart>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Initializes a new part.
	/// </summary>
	protected CommonBasePart(PartRules rules, IntVector2 loc, int rot, bool flipX)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Location = loc;
		rot = (rules.IsRotateable ? Mathx.Wrap(rot, 4) : 0);
		flipX = rules.IsFlippable & flipX;
		_rotFlip = rot | (flipX ? 4 : 0);
	}

	/// <summary>
	/// Returns this part's rect or, if specified, its physical rect.
	/// </summary>
	public IntRect GetRect(PartRectType rectType)
	{
		return rectType switch
		{
			PartRectType.Normal => Rect, 
			PartRectType.Physical => PhysicalRect, 
			_ => throw new NotSupportedException($"Unknown PartRectType '{rectType}'."), 
		};
	}

	/// <summary>
	/// Returns all of the cells occupied by this part.
	/// </summary>
	public IEnumerable<IntVector2> GetCells(PartRectType rectType = PartRectType.Normal)
	{
		return GetRect(rectType);
	}

	/// <summary>
	/// Returns all of the cells adjacent to this part.
	/// </summary>
	public IEnumerable<IntVector2> GetAdjacentCells(PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		return GetRect(rectToCheck).GetAdjacentCells(adjacency);
	}

	/// <summary>
	/// Returns all of the cells adjacent to this part.
	/// </summary>
	public IEnumerable<(IntVector2 Cell, AdjacencyFlags Adjacency)> GetAdjacentCellsWithAdjacency(PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		return GetRect(rectToCheck).GetAdjacentCellsWithAdjacency(adjacency);
	}

	/// <summary>
	/// Returns all of the cells that are prohibited by this part.
	/// </summary>
	public IEnumerable<(ID<ProhibitCategory> Category, IntVector2 Cell)> GetProhibitedCells()
	{
		return Rules.GetProhibitedCells(Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns all of the additional cells that are prohibited by this part.
	/// </summary>
	public IEnumerable<IntVector2> GetProhibitedCells(ID<ProhibitCategory> category)
	{
		return Rules.GetProhibitedCells(category, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns the rectangles that are blocking other parts from being added.
	/// </summary>
	public IEnumerable<(ID<ProhibitCategory> Category, IntRect Rect)> GetProhibitedRects()
	{
		return Rules.GetProhibitedRects(Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns the rectangles that are blocking other parts from being added.
	/// </summary>
	public IEnumerable<IntRect> GetProhibitedRects(ID<ProhibitCategory> category)
	{
		return Rules.GetProhibitedRects(category, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns whether there is a wall between this part and the specified cell of the specified part.
	/// Assumes that the specified part is either this part or immediately adjacent.
	/// </summary>
	/// <param name="checkDoors">If true, this will return false if there is a wall with a door.</param>
	public bool IsWalledAgainst(CommonBasePart adjPart, IntVector2 cell, bool checkDoors = true)
	{
		if (adjPart == null)
		{
			throw new ArgumentNullException("adjPart");
		}
		if (adjPart == this || (!Rules.IsWalled && !adjPart.Rules.IsWalled && Rules.IsExternal == adjPart.Rules.IsExternal))
		{
			return false;
		}
		if (checkDoors)
		{
			if (cell.X < Rect.Left)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Right);
			}
			if (cell.X >= Rect.Right)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Left);
			}
			if (cell.Y < Rect.Top)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Down);
			}
			if (cell.Y >= Rect.Bottom)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Up);
			}
			throw new Exception("Internal error: Specified cell was not expected.");
		}
		return true;
	}

	/// <summary>
	/// Returns whether there is a wall between this part and the specified cell of the specified part.
	/// Assumes that the specified part is either this part or immediately adjacent.
	/// </summary>
	/// <param name="checkDoors">If true, this will return false if there is a wall with a door.</param>
	public bool IsWalledAgainst(PartRules adjPart, IntVector2 cell, bool checkDoors = true)
	{
		if (adjPart == null)
		{
			throw new ArgumentNullException("adjPart");
		}
		if (Rect.Contains(in cell) || !Rules.IsWalledAgainst(adjPart))
		{
			return false;
		}
		if (checkDoors)
		{
			if (cell.X < Rect.Left)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Right);
			}
			if (cell.X >= Rect.Right)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Left);
			}
			if (cell.Y < Rect.Top)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Down);
			}
			if (cell.Y >= Rect.Bottom)
			{
				return !ShipHasDoorAt(cell, TravelDirection.Up);
			}
			throw new Exception("Internal error: Specified cell was not expected.");
		}
		return true;
	}

	/// <summary>
	/// Returns whether a door is allowed to be placed between this part and the specified cell.
	/// Assumes that the specified cell is one adjacent to this part, and not a cell far away from or inside this part.
	/// </summary>
	public bool AllowsDoorAt(IntVector2 cell)
	{
		return Rules.AllowsDoorAt(cell, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns whether crew travel through the specified cell is blocked.
	/// </summary>
	public bool IsTravelBlocked(IntVector2 cell, TravelDirection dir)
	{
		return Rules.IsTravelBlocked(cell, dir, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns whether this part is currently in the specified control group.
	/// </summary>
	public bool IsInControlGroup(int group)
	{
		if (Ship.Metadata.PartControlGroups.TryGetValue(group, out HashSet<PartSaveData> parts))
		{
			return parts.Contains(new PartSaveData(this));
		}
		return false;
	}

	/// <summary>
	/// Returns whether this part is an underlying part of the specified part.
	/// </summary>
	public bool IsUnderlyingOf(PartInfo part, bool includeTempConstruction = true)
	{
		if (part.Rules.UnderlyingPartPerTile == Rules.ID || (includeTempConstruction && part.Rules.TempConstructionPartPerTile == Rules.ID))
		{
			return part.PhysicalRect.Contains(Location);
		}
		if (part.Rules.UnderlyingPart == Rules.ID)
		{
			if (part.Location == Location && (!Rules.IsRotateable || part.Rotation == Rotation))
			{
				if (Rules.IsFlippable)
				{
					return part.FlipX == FlipX;
				}
				return true;
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Transforms a rules-relative point to a ship-relative point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2 TransformPointFromRules(Vector2 rulesPoint)
	{
		return Rules.GetShipRelativePoint(rulesPoint, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a ship-relative point to a rules-relative point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2 TransformPointToRules(Vector2 shipPoint)
	{
		return Rules.GetRulesRelativePoint(shipPoint, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a rules-relative offset vector to a ship-relative offset.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2 TransformOffsetFromRules(Vector2 rulesOffset)
	{
		return PartRules.GetShipRelativeOffset(rulesOffset, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a rules-relative offset vector to a ship-relative offset.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vector2 TransformOffsetToRules(Vector2 shipOffset)
	{
		return PartRules.GetRulesRelativeOffset(shipOffset, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a rules-relative direction to a ship-relative direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Direction TransformDirectionFromRules(Direction rulesDir)
	{
		return PartRules.GetShipRelativeDirection(rulesDir, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a ship-relative direction to a ship-relative rotation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Direction TransformDirectionToRules(Direction shipDir)
	{
		return PartRules.GetRulesRelativeDirection(shipDir, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a rules-relative angle offset to a ship-relative angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Angle TransformAngleFromRules(Angle rulesAngle)
	{
		return PartRules.GetShipRelativeAngle(rulesAngle, Rotation, FlipX);
	}

	/// <summary>
	/// Transforms a ship-relative angle offset to a rules-relative angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Angle TransformAngleToRules(Angle shipAngle)
	{
		return PartRules.GetRulesRelativeAngle(shipAngle, Rotation, FlipX);
	}

	/// <summary>
	/// Returns whether this BulletTargetable matches the specified set of categories.
	/// </summary>
	public bool MatchesCategories(HashSet<ID<PartCategory>> categories)
	{
		if (categories == null)
		{
			throw new ArgumentNullException("categories");
		}
		return categories.Overlaps(Rules.TypeCategories);
	}

	/// <summary>
	/// Returns the string representation of this part.
	/// </summary>
	public override string ToString()
	{
		return $"{{{Rules.ID}; Location={Location}; Rotation={Rotation}; FlipX={FlipX}}}";
	}

	/// <summary>
	/// Should be called ONLY BY the CommonBasePartsManager when the ship has become activated.
	/// </summary>
	void CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers.OnShipActivated()
	{
		if (_selfActive)
		{
			_events.Get<Action<CommonBasePart>>(E_ACTIVATED)?.Invoke(this);
		}
	}

	/// <summary>
	/// Should be called ONLY BY the CommonBasePartsManager when the ship has become deactivated.
	/// </summary>
	void CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers.OnShipDeactivated()
	{
		if (_selfActive)
		{
			_events.Get<Action<CommonBasePart>>(E_DEACTIVATED)?.Invoke(this);
		}
	}

	/// <summary>
	/// Should be called ONLY BY the CommonBasePartsManager when a part has been added adjacent to this part.
	/// </summary>
	void CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers.OnAdjacentPartAdded(CommonBasePart adjPart)
	{
		_events.Get<Action<CommonBasePart>>(E_ADJ_PART_ADDED)?.Invoke(adjPart);
	}

	/// <summary>
	/// Should be called ONLY BY the CommonBasePartsManager when a part adjacent to this part has been removed.
	/// </summary>
	void CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers.OnAdjacentPartRemoved(CommonBasePart adjPart)
	{
		_events.Get<Action<CommonBasePart>>(E_ADJ_PART_REMOVED)?.Invoke(adjPart);
	}

	/// <summary>
	/// Returns whether the ship has a door at the specified cell and travel direction.
	/// </summary>
	protected abstract bool ShipHasDoorAt(IntVector2 cell, TravelDirection dir);

	/// <summary>
	/// Called when this part is about to be attached to the specified ship.
	/// </summary>
	protected virtual void OnAttaching(Ship ship, out bool processComponentModifications)
	{
		processComponentModifications = false;
	}

	/// <summary>
	/// Called when this part has been attached to a ship.
	/// </summary>
	protected virtual void OnAttached(bool processComponentModifications)
	{
	}

	/// <summary>
	/// Called when this part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnDetaching(out bool processComponentModifications)
	{
		processComponentModifications = false;
	}

	/// <summary>
	/// Called when this part has been detached from the specified ship.
	/// </summary>
	protected virtual void OnDetached(Ship ship, bool processComponentModifications)
	{
	}
}
