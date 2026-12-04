using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.IO;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// The base class for a collection of parts.
/// </summary>
internal abstract class CommonBasePartsManager<TPart> : SimpleShipComponent, IEnumerable<TPart>, IEnumerable, ICommonBasePartsSource<TPart> where TPart : CommonBasePart
{
	/// <summary>
	/// Contains methods of CommonBasePart that should only be called by CommonBasePartsManager.
	/// </summary>
	public interface ICommonBasePartMembers
	{
		/// <summary>
		/// Sets the ship that contains this part.
		/// </summary>
		Ship? Ship { set; }

		/// <summary>
		/// Should be called ONLY BY the CommonBasePartsManager when the ship has become activated.
		/// </summary>
		void OnShipActivated();

		/// <summary>
		/// Should be called ONLY BY the CommonBasePartsManager when the ship has become deactivated.
		/// </summary>
		void OnShipDeactivated();

		/// <summary>
		/// Should be called ONLY BY the CommonBasePartsManager when a part has been added adjacent to this part.
		/// </summary>
		void OnAdjacentPartAdded(CommonBasePart adjPart);

		/// <summary>
		/// Should be called ONLY BY the CommonBasePartsManager when a part adjacent to this part has been removed.
		/// </summary>
		void OnAdjacentPartRemoved(CommonBasePart adjPart);
	}

	private readonly List<TPart> _orderedParts = new List<TPart>();

	private readonly Dictionary<IntVector2, TPart> _partsByCell = new Dictionary<IntVector2, TPart>();

	private readonly Dictionary<ID<PartCategory>, HashSet<TPart>> _partsByCategory = new Dictionary<ID<PartCategory>, HashSet<TPart>>();

	private readonly Dictionary<(ID<ProhibitCategory> Category, IntVector2 Cell), int> _prohibitCounts = new Dictionary<(ID<ProhibitCategory>, IntVector2), int>();

	private readonly GeoTree<TPart, Rect> _partsTree = new GeoTree<TPart, Rect>();

	private readonly Dictionary<TPart, int> _partsTreeKeys = new Dictionary<TPart, int>();

	private readonly Dictionary<(IntVector2 ExternalCell, IntVector2 InternalCell), List<TPart>> _virtualInternalCells = new Dictionary<(IntVector2, IntVector2), List<TPart>>();

	private TempList<IntVector2>? _convexHull;

	private IntRect? _cachedBoundingRect;

	private Circle? _cachedBoundingCircle;

	private bool _isBoundingCircleDirty;

	private IntRect? _cachedDiagonalBounds;

	private Vector2? _cachedWorldCenter;

	private Circle? _cachedWorldCircle;

	/// <summary>
	/// Gets the total number of parts in this manager.
	/// </summary>
	public int Count => _orderedParts.Count;

	/// <summary>
	/// Gets whether this manager contains any parts.
	/// </summary>
	[MemberNotNullWhen(true, new string[] { "BoundingCircle", "BoundingRect", "DiagonalBounds", "DiagonalBoundingRect" })]
	public bool HasParts
	{
		[MemberNotNullWhen(true, new string[] { "BoundingCircle", "BoundingRect", "DiagonalBounds", "DiagonalBoundingRect" })]
		get
		{
			return Count > 0;
		}
	}

	/// <summary>
	/// Gets the part at the specified cell, or null if there is no part there.
	/// </summary>
	public TPart? this[IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal]
	{
		get
		{
			if (!_partsByCell.TryGetValue(cell, out var ret))
			{
				return null;
			}
			switch (rectToCheck)
			{
			case PartRectType.Normal:
				return ret;
			case PartRectType.Physical:
				if (!ret.PhysicalRect.Contains(in cell))
				{
					return null;
				}
				return ret;
			default:
				throw new NotSupportedException($"Unknown PartRectType '{rectToCheck}'.");
			}
		}
	}

	/// <summary>
	/// Gets the part at the specified cell, or null if there is no part there.
	/// </summary>
	public TPart? this[int column, int row, PartRectType rectToCheck = PartRectType.Normal] => this[new IntVector2(column, row), rectToCheck];

	/// <summary>
	/// Gets the part at the specified index according to part sort order.
	/// Note that part indices may change as parts are added or removed.
	/// </summary>
	public TPart this[int index] => _orderedParts[index];

	/// <summary>
	/// Gets the bounding rect around all of the parts in this manager, or null if there are no parts.
	/// </summary>
	public IntRect? BoundingRect => _cachedBoundingRect ?? (_cachedBoundingRect = CalculateBoundingRect());

	/// <summary>
	/// Gets the bounding circle around all of the parts in this manager, or null if there are no parts.
	/// </summary>
	public Circle? BoundingCircle => _cachedBoundingCircle ?? UpdateBoundingCircle();

	/// <summary>
	/// Gets the diagonal bounding rect around all of the parts in this manager, or null if there are no parts.
	/// The "top" of the rect matches northeast-most point on the ship.
	/// The "right" of the rect matches the southeast-most point on the ship.
	/// The "bottom" of the rect matches the southwest-most point on the ship.
	/// The "left" of the rect matches the northwest-most point on the ship.
	/// One integer coordinate of the rect is equal to a whole tile diagonal.
	/// </summary>
	public IntRect? DiagonalBounds => _cachedDiagonalBounds ?? (_cachedDiagonalBounds = CalculateDiagonalBounds());

	/// <summary>
	/// Gets a ship-relative RotRect around all of the parts in this manager, but rotated by 45 degrees relative to the ship.
	/// </summary>
	public RotRect? DiagonalBoundingRect
	{
		get
		{
			IntRect? diagonalBounds = DiagonalBounds;
			if (diagonalBounds.HasValue)
			{
				IntRect bounds = diagonalBounds.GetValueOrDefault();
				float left = (float)bounds.Left * 1.4142135f;
				float top = (float)bounds.Top * 1.4142135f;
				float right = (float)bounds.Right * 1.4142135f;
				float bottom = (float)bounds.Bottom * 1.4142135f;
				return Rect.FromEdges(left, top, right, bottom).RotateAroundOrigin(Direction.DownRight);
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the world-relative bounding circle around all of the parts in this manager.
	/// </summary>
	public Circle WorldBoundingCircle
	{
		get
		{
			Circle valueOrDefault = _cachedWorldCircle.GetValueOrDefault();
			if (!_cachedWorldCircle.HasValue)
			{
				valueOrDefault = new Circle(WorldCenter, WorldBoundingRadius);
				_cachedWorldCircle = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the deterministic world-relative bounding circle around all of the parts in this ship.
	/// </summary>
	public Circle DetWorldBoundingCircle => new Circle(DetWorldCenter, WorldBoundingRadius);

	/// <summary>
	/// Gets the ship-relative bounding radius of the parts in this manager, or 0 if there are no parts.
	/// </summary>
	public float BoundingRadius => BoundingCircle?.Radius ?? 0f;

	/// <summary>
	/// Gets the world-relative bounding radius of the parts in this manager, or 0 if there are no parts.
	/// This is deterministic because a ship's scale is constant.
	/// </summary>
	public float WorldBoundingRadius => BoundingRadius * Ship.UniformScale;

	/// <summary>
	/// Gets the total mass of the parts in this manager.
	/// </summary>
	public float Mass { get; private set; }

	/// <summary>
	/// Gets the ship-relative center of volume of the parts in this manager.
	/// </summary>
	public Vector2 LocalCenter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return BoundingCircle?.Center ?? Vector2.Zero;
		}
	}

	/// <summary>
	/// Gets the world-relative center of volume of the parts in this manager.
	/// </summary>
	public Vector2 WorldCenter
	{
		get
		{
			Vector2 valueOrDefault = _cachedWorldCenter.GetValueOrDefault();
			if (!_cachedWorldCenter.HasValue)
			{
				valueOrDefault = Ship.TransformPointToWorld(LocalCenter);
				_cachedWorldCenter = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current deterministic world-relative center of this ship.
	/// </summary>
	public Vector2 DetWorldCenter => Ship.DetTransformPointToWorld(LocalCenter);

	/// <summary>
	/// Gets the total value of all parts currently on the ship, excluding subtractions for any necessary repairs or resources stored.
	/// </summary>
	public int TotalMoneyValue { get; private set; }

	/// <summary>
	/// Gets the total number of crew slots provided by all parts.
	/// </summary>
	public int TotalCrewCapacity { get; private set; }

	/// <summary>
	/// Gets the total number of command points being used by all blueprint parts.
	/// </summary>
	public int CommandPointsUsed { get; private set; }

	/// <summary>
	/// Gets the total number of command points being provided by all blueprint parts.
	/// </summary>
	public int CommandPointsProvided { get; private set; }

	/// <summary>
	/// Gets the total number of command points remaining.
	/// </summary>
	public int CommandPointsRemaining => CommandPointsProvided - CommandPointsUsed;

	/// <summary>
	/// Invoked immediately before a part is added to this manager.
	/// </summary>
	public event Action<TPart>? PartAdding;

	/// <summary>
	/// Invoked immediately after a part is added to this manager.
	/// </summary>
	public event Action<TPart>? PartAdded;

	/// <summary>
	/// Invoked immediately before a part is removed from this manager.
	/// </summary>
	public event EventHandler<PartRemovalArgs<TPart>>? PartRemoving;

	/// <summary>
	/// Invoked immediately after a part is removed from this manager.
	/// </summary>
	public event Action<TPart>? PartRemoved;

	/// <summary>
	/// Invoked immediately before a part is added to or removed from this manager.
	/// </summary>
	public event EventHandler<EventArgs>? PartsChanging;

	/// <summary>
	/// Invoked immediately after a part is added or removed from this manager.
	/// </summary>
	public event EventHandler<EventArgs>? PartsChanged;

	/// <summary>
	/// Invoked when a particular cell has become prohibited.
	/// </summary>
	public event Action<ID<ProhibitCategory>, IntVector2>? ProhibitedCellAdded;

	/// <summary>
	/// Invoked when a particular cell is no longer prohibited.
	/// </summary>
	public event Action<ID<ProhibitCategory>, IntVector2>? ProhibitedCellRemoved;

	/// <summary>
	/// Invoked when the <see cref="P:Cosmoteer.Ships.Parts.CommonBasePartsManager`1.BoundingCircle" /> value changes.
	/// </summary>
	public event EventHandler<EventArgs>? BoundingCircleChanged;

	/// <summary>
	/// Initializes a new CommonBasePartsManager.
	/// </summary>
	protected CommonBasePartsManager(Ship ship)
		: base(ship)
	{
		ship.WorldTransformChanged += OnWorldTransformChanged;
		ship.Activated += OnShipActivated;
		ship.Deactivated += OnShipDeactivated;
	}

	/// <summary>
	/// Returns an array of PartSaveData objects describing the data to save for each part.
	/// </summary>
	public PartSaveData[] GetSaveData()
	{
		PartSaveData[] ret = new PartSaveData[Count];
		int i = 0;
		using List<TPart>.Enumerator enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TPart part = enumerator.Current;
			ret[i++] = new PartSaveData(part);
		}
		return ret;
	}

	/// <summary>
	/// Returns a string which represents a hash of these parts.
	/// </summary>
	public string GetHashString()
	{
		using HashWriter hw = new HashWriter();
		PartSaveData[] saveData = GetSaveData();
		for (int i = 0; i < saveData.Length; i++)
		{
			PartSaveData psd = saveData[i];
			hw.Write((int)psd.ID);
			hw.Write(psd.Location);
			hw.Write(psd.Rotation);
			hw.Write(psd.FlipX);
		}
		return hw.ComputeHashString();
	}

	/// <summary>
	/// Adds an arbitrary amount of mass centered at the specified location.
	/// This doesn't change the actual physical properties of the ship.
	/// It merely changes the total recorded mass.
	/// </summary>
	public void AddArbitraryMass(float mass)
	{
		Mass += mass;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of this manager's parts.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of this manager's parts.
	/// </summary>
	IEnumerator<TPart> IEnumerable<TPart>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of this manager's parts.
	/// </summary>
	public List<TPart>.Enumerator GetEnumerator()
	{
		return _orderedParts.GetEnumerator();
	}

	/// <summary>
	/// Returns whether this manager contains the specified part.
	/// </summary>
	public bool HasPart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_partsByCell.TryGetValue(part.Location, out var existing))
		{
			return part == existing;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there exists a part at the specified cell.
	/// </summary>
	public bool HasPartAt(IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal, Predicate<TPart>? condition = null)
	{
		TPart part = this[cell, rectToCheck];
		if (part != null)
		{
			return condition?.Invoke(part) ?? true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there exists a part at the specified cell.
	/// </summary>
	public bool HasPartAt(int column, int row, PartRectType rectToCheck = PartRectType.Normal, Predicate<TPart>? condition = null)
	{
		return HasPartAt(new IntVector2(column, row), rectToCheck, condition);
	}

	/// <summary>
	/// Returns whether there exists any parts intersecting with the specified rect.
	/// </summary>
	public bool HasPartAt(IntRect rect, PartRectType rectToCheck = PartRectType.Normal, Predicate<TPart>? condition = null)
	{
		for (int x = rect.Left; x < rect.Right; x++)
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				if (HasPartAt(x, y, rectToCheck, condition))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any parts adjacent to the specified rect.
	/// </summary>
	public bool HasPartAdjacentTo(IntRect rect, PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		foreach (IntVector2 cell in rect.GetAdjacentCells(adjacency))
		{
			if (this[cell, rectToCheck] != null)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any parts adjacent to the specified cell.
	/// </summary>
	public bool HasPartAdjacentTo(IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		if ((adjacency & AdjacencyFlags.TopLeft) != 0 && this[new IntVector2(cell.X - 1, cell.Y - 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.Top) != 0 && this[new IntVector2(cell.X, cell.Y - 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.TopRight) != 0 && this[new IntVector2(cell.X + 1, cell.Y - 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.Right) != 0 && this[new IntVector2(cell.X + 1, cell.Y), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.BottomRight) != 0 && this[new IntVector2(cell.X + 1, cell.Y + 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.Bottom) != 0 && this[new IntVector2(cell.X, cell.Y + 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.BottomLeft) != 0 && this[new IntVector2(cell.X - 1, cell.Y + 1), rectToCheck] != null)
		{
			return true;
		}
		if ((adjacency & AdjacencyFlags.Left) != 0 && this[new IntVector2(cell.X - 1, cell.Y), rectToCheck] != null)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the number of parts adjacent to the specified cell.
	/// </summary>
	public int CountPartsAdjacentTo(IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		int ret = 0;
		if ((adjacency & AdjacencyFlags.TopLeft) != 0 && this[new IntVector2(cell.X - 1, cell.Y - 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.Top) != 0 && this[new IntVector2(cell.X, cell.Y - 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.TopRight) != 0 && this[new IntVector2(cell.X + 1, cell.Y - 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.Right) != 0 && this[new IntVector2(cell.X + 1, cell.Y), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.BottomRight) != 0 && this[new IntVector2(cell.X + 1, cell.Y + 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.Bottom) != 0 && this[new IntVector2(cell.X, cell.Y + 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.BottomLeft) != 0 && this[new IntVector2(cell.X - 1, cell.Y + 1), rectToCheck] != null)
		{
			ret++;
		}
		if ((adjacency & AdjacencyFlags.Left) != 0 && this[new IntVector2(cell.X - 1, cell.Y), rectToCheck] != null)
		{
			ret++;
		}
		return ret;
	}

	/// <summary>
	/// Returns the parts that are adjacent to the specified rect.
	/// </summary>
	public IEnumerable<TPart> GetAdjacentParts(IntRect rect, PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		TPart prevPart = null;
		foreach (IntVector2 cell in rect.GetAdjacentCells(adjacency))
		{
			TPart p = this[cell, rectToCheck];
			if (p != null && p != prevPart)
			{
				prevPart = p;
				yield return p;
			}
		}
	}

	/// <summary>
	/// Returns the parts that are adjacent to the specified rect.
	/// </summary>
	public IEnumerable<(TPart Part, AdjacencyFlags Adjacency)> GetAdjacentPartsWithAdjacency(IntRect rect, PartRectType rectToCheck = PartRectType.Normal, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		TPart prevPart = null;
		foreach (var item in rect.GetAdjacentCellsWithAdjacency(adjacency))
		{
			IntVector2 cell = item.Cell;
			AdjacencyFlags adj = item.Adjacency;
			TPart p = this[cell, rectToCheck];
			if (p != null && p != prevPart)
			{
				prevPart = p;
				yield return (Part: p, Adjacency: adj);
			}
		}
	}

	/// <summary>
	/// Returns the existing part that matches the specified rules, location, rotation, and flip.
	/// Returns null if there is no such part that matches exactly.
	/// </summary>
	public TPart? GetExactPart(PartRules rules, IntVector2 loc, int rot, bool flipX, PartRectType rectToCheck = PartRectType.Normal)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		TPart part = this[loc, rectToCheck];
		if (part != null && part.Rules == rules && part.Location == loc && part.Rotation == rot && part.FlipX == flipX)
		{
			return part;
		}
		return null;
	}

	/// <summary>
	/// Returns the existing part that matches the specified PartInfo.
	/// Returns null if there is no such part that matches exactly.
	/// </summary>
	public TPart? GetExactPart(PartInfo pi, PartRectType rectToCheck = PartRectType.Normal)
	{
		TPart part = this[pi.Location, rectToCheck];
		if (part != null && part.Rules == pi.Rules && part.Location == pi.Location && part.Rotation == pi.Rotation && part.FlipX == pi.FlipX)
		{
			return part;
		}
		return null;
	}

	/// <summary>
	/// Returns the existing part that matches the specified rules and rect.
	/// Returns null if there is no such part that matches exactly.
	/// </summary>
	public TPart? GetExactPart(PartRules rules, IntRect rect, PartRectType rectToCheck = PartRectType.Normal)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		TPart part = this[rect.Location, rectToCheck];
		if (part != null && part.Rules == rules && part.GetRect(rectToCheck) == rect)
		{
			return part;
		}
		return null;
	}

	/// <summary>
	/// Returns the existing part that matches the specified PartSaveData.
	/// Returns null if there is no such part that matches exactly.
	/// </summary>
	public TPart? GetExactPart(PartSaveData psd, PartRectType rectToCheck = PartRectType.Normal)
	{
		if (Ship.Rules.PartsByID.TryGetValue(psd.ID, out PartRules rules))
		{
			return GetExactPart(rules, psd.Location - rules.GetSaveLocationOffset(psd.Rotation, psd.FlipX), psd.Rotation, psd.FlipX, rectToCheck);
		}
		return null;
	}

	/// <summary>
	/// Returns the part that matches the specified part, or null if there is no match.
	/// </summary>
	public TPart? GetMatchingPart(CommonBasePart part)
	{
		return GetExactPart(part.Rules, part.Location, part.Rotation, part.FlipX);
	}

	/// <summary>
	/// Returns whether it is illegal to have a part occupying the specified cell.
	/// </summary>
	public bool IsProhibitedAt(ID<ProhibitCategory> category, IntVector2 cell)
	{
		return GetProhibitCount(category, cell) > 0;
	}

	/// <summary>
	/// Returns whether it is illegal to have a part occupying the specified cell.
	/// </summary>
	public bool IsProhibitedAt(ID<ProhibitCategory> category, int column, int row)
	{
		return GetProhibitCount(category, new IntVector2(column, row)) > 0;
	}

	/// <summary>
	/// Returns whether it is illegal to have a part occupying any of the cells in the specified rect.
	/// </summary>
	public bool IsProhibitedAt(ID<ProhibitCategory> category, IntRect rect)
	{
		for (int x = rect.Left; x < rect.Right; x++)
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				if (IsProhibitedAt(category, x, y))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the cells that are prohibited.
	/// </summary>
	public IEnumerable<(ID<ProhibitCategory> Category, IntVector2 Cell)> GetProhibitedCells()
	{
		return _prohibitCounts.Keys;
	}

	/// <summary>
	/// Returns all of the parts (if any) that are causing the specified cell to be prohibited.
	/// </summary>
	public IEnumerable<TPart> GetPartsCausingProhibition(ID<ProhibitCategory> category, IntVector2 cell)
	{
		_prohibitCounts.TryGetValue((category, cell), out var count);
		if (count == 0)
		{
			yield break;
		}
		using List<TPart>.Enumerator enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TPart part = enumerator.Current;
			foreach (IntRect prohibitedRect in part.GetProhibitedRects(category))
			{
				if (prohibitedRect.Contains(in cell))
				{
					yield return part;
					count--;
					if (count <= 0)
					{
						yield break;
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the part underneath the specified world-relative point, or null if there is no such part.
	/// </summary>
	public TPart? GetPartUnderWorldPoint(Vector2 worldPoint, PartRectType rectToCheck = PartRectType.Normal)
	{
		return GetPartUnderShipPoint(Ship.TransformPointFromWorld(worldPoint), rectToCheck);
	}

	/// <summary>
	/// Returns the part underneath the specified deterministic world-relative point, or null if there is no such part.
	/// </summary>
	public TPart? GetPartUnderDetWorldPoint(Vector2 worldPoint, PartRectType rectToCheck = PartRectType.Normal)
	{
		return GetPartUnderShipPoint(Ship.DetTransformPointFromWorld(worldPoint), rectToCheck);
	}

	/// <summary>
	/// Returns the part underneath the specified ship-relative point, or null if there is no such part.
	/// </summary>
	public TPart? GetPartUnderShipPoint(Vector2 shipPoint, PartRectType rectToCheck = PartRectType.Normal)
	{
		return this[Cosmoteer.Ships.Ship.GetCellFromShipLoc(shipPoint), rectToCheck];
	}

	/// <summary>
	/// Returns the cells that are currently occupied by parts.
	/// </summary>
	public IEnumerable<IntVector2> GetOccupiedCells(PartRectType rectType)
	{
		if (rectType != PartRectType.Normal)
		{
			return _partsByCell.Keys.Where((IntVector2 cell) => _partsByCell[cell].GetRect(rectType).Contains(in cell));
		}
		return _partsByCell.Keys;
	}

	/// <summary>
	/// Returns all of the parts that are in the specified category.
	/// </summary>
	public IReadOnlyCollection<TPart> GetPartsInCategory(ID<PartCategory> category)
	{
		if (!_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
		{
			_partsByCategory.Add(category, set = new HashSet<TPart>());
		}
		return set;
	}

	/// <summary>
	/// Returns all of the parts in the specified category that match the specified predicate.
	/// </summary>
	public IEnumerable<TPart> GetPartsInCategory(ID<PartCategory> category, Predicate<TPart> predicate)
	{
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		if (!_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
		{
			yield break;
		}
		foreach (TPart part in set)
		{
			if (predicate(part))
			{
				yield return part;
			}
		}
	}

	/// <summary>
	/// Returns the number of parts in the specified category.
	/// </summary>
	public int CountPartsInCategory(ID<PartCategory> category)
	{
		if (_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
		{
			return set.Count;
		}
		return 0;
	}

	/// <summary>
	/// Returns whether there is at least one part in the specified category.
	/// </summary>
	public bool HasPartsInCategory(ID<PartCategory> category)
	{
		if (_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
		{
			return set.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is at least one part in the specified category that matches the specified predicate.
	/// </summary>
	public bool HasPartsInCategory(ID<PartCategory> category, Predicate<TPart> predicate)
	{
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		if (_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
		{
			foreach (TPart part in set)
			{
				if (predicate(part))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether all of the specified prerequisite categories are met with at least one part in each category.
	/// </summary>
	public bool HasPartsInCategories(HashSet<ID<PartCategory>> categories)
	{
		if (categories == null)
		{
			throw new ArgumentNullException("categories");
		}
		foreach (ID<PartCategory> category in categories)
		{
			if (!HasPartsInCategory(category))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether any of the parts intersect with the specified ship-relative shape.
	/// </summary>
	public bool IntersectsWithLocalShape<T>(T localShape, Predicate<TPart>? condition = null) where T : IShapeMethods<Rect>
	{
		if (condition == null)
		{
			return _partsTree.HasIntersectsWith(localShape);
		}
		foreach (Geo<TPart, Rect> item in _partsTree.FindIntersectsWith(localShape))
		{
			if (condition(item.Object))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the parts that intersect with the specified ship-relative shape.
	/// </summary>
	public IEnumerable<TPart> FindIntersectsWithLocalShape<T>(T localShape, Predicate<TPart>? condition = null) where T : IShapeMethods<Rect>
	{
		if (condition == null)
		{
			return from geo in _partsTree.FindIntersectsWith(localShape)
				select geo.Object;
		}
		return _GetConditionEnumerable();
		IEnumerable<TPart> _GetConditionEnumerable()
		{
			foreach (Geo<TPart, Rect> item in _partsTree.FindIntersectsWith(localShape))
			{
				TPart part = item.Object;
				if (condition(part))
				{
					yield return part;
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the parts that intersect with the specified ship-relative shape.
	/// </summary>
	public void FindIntersectsWithLocalShape<T>(T localShape, ICollection<TPart> found, Predicate<TPart>? condition = null) where T : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<TPart, Rect>> geos = TempList<Geo<TPart, Rect>>.Alloc();
		_partsTree.FindIntersectsWith(localShape, geos);
		for (int i = 0; i < geos.Count; i++)
		{
			TPart part = geos[i].Object;
			if (condition == null || condition(part))
			{
				found.Add(part);
			}
		}
	}

	/// <summary>
	/// Returns whether any of the parts intersect with the specified world-relative shape.
	/// </summary>
	public bool IntersectsWithWorldShape<T>(T worldShape, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		return IntersectsWithLocalShape(localShape, condition);
	}

	/// <summary>
	/// Returns all of the parts that intersect with the specified world-relative shape.
	/// </summary>
	public IEnumerable<TPart> FindIntersectsWithWorldShape<T>(T worldShape, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		return FindIntersectsWithLocalShape(localShape, condition);
	}

	/// <summary>
	/// Fills the specified collection with all of the parts that intersect with the specified world-relative shape.
	/// </summary>
	public void FindIntersectsWithWorldShape<T>(T worldShape, ICollection<TPart> found, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		FindIntersectsWithLocalShape(localShape, found, condition);
	}

	/// <summary>
	/// Returns whether any of the parts intersect with the specified physics-world-relative shape.
	/// </summary>
	public bool DetIntersectsWithWorldShape<T>(T worldShape, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.DetTransformShapeFromWorld(worldShape);
		return IntersectsWithLocalShape(localShape, condition);
	}

	/// <summary>
	/// Returns all of the parts that intersect with the specified physics-world-relative shape.
	/// </summary>
	public IEnumerable<TPart> DetFindIntersectsWithWorldShape<T>(T worldShape, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.DetTransformShapeFromWorld(worldShape);
		return FindIntersectsWithLocalShape(localShape, condition);
	}

	/// <summary>
	/// Fills the specified collection with all of the parts that intersect with the specified physics-world-relative shape.
	/// </summary>
	public void DetFindIntersectsWithWorldShape<T>(T worldShape, ICollection<TPart> found, Predicate<TPart>? condition = null) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.DetTransformShapeFromWorld(worldShape);
		FindIntersectsWithLocalShape(localShape, found, condition);
	}

	/// <summary>
	/// Returns the part that is closest to the specified ship-relative point.
	/// </summary>
	public TPart? FindClosestToLocalPoint(Vector2 point, Predicate<TPart>? condition = null)
	{
		if (condition == null)
		{
			(Geo<TPart, Rect>, float)? tuple = _partsTree.FindSingleClosest(point);
			if (!tuple.HasValue)
			{
				return null;
			}
			return tuple.GetValueOrDefault().Item1.Object;
		}
		foreach (var found in _partsTree.FindClosest(point))
		{
			if (condition(found.Geo.Object))
			{
				return found.Geo.Object;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the part that is closest to the specified world-relative point.
	/// </summary>
	public TPart? FindClosestToWorldPoint(Vector2 point, Predicate<TPart>? condition = null)
	{
		Vector2 localPoint = Ship.TransformPointFromWorld(point);
		return FindClosestToLocalPoint(localPoint, condition);
	}

	/// <summary>
	/// Returns the part that is closest to the specified physics-world-relative point.
	/// </summary>
	public TPart? DetFindClosestToWorldPoint(Vector2 point, Predicate<TPart>? condition = null)
	{
		Vector2 localPoint = Ship.DetTransformPointToWorld(point);
		return FindClosestToLocalPoint(localPoint, condition);
	}

	/// <summary>
	/// Returns all of the parts whose selection ID matches the specified selection ID of the specified part.
	/// </summary>
	/// <param name="dontCheckRotationFlip">
	/// If false, all parts with matching type IDs will be returned, even if their rotations or flips differ.
	/// If true and the specified part's SelectionTypeByRotation is true, then only those parts with both matching type IDs and matching rotations will be returned.
	/// </param>
	/// <param name="exactType">If true, only parts of the exact same type will be selected.</param>
	public IEnumerable<TPart> GetPartsMatchingSelection(TPart selectedPart, bool dontCheckRotationFlip, bool exactType)
	{
		if (selectedPart == null)
		{
			throw new ArgumentNullException("selectedPart");
		}
		ID<PartRules> idToMatch = (exactType ? selectedPart.Rules.ID : (selectedPart.Rules.SelectionTypeID ?? selectedPart.Rules.ID));
		foreach (TPart part in _orderedParts)
		{
			ID<PartRules> partID = (exactType ? part.Rules.ID : (part.Rules.SelectionTypeID ?? part.Rules.ID));
			if (part != selectedPart && partID == idToMatch && (dontCheckRotationFlip || !selectedPart.Rules.SelectionTypeByRotation || CheckPartRotationFlipMatch(selectedPart, part)))
			{
				yield return part;
			}
		}
	}

	/// <summary>
	/// Returns all of the parts whose selection ID matches the specified selection ID of the specified part
	/// and that are contiguous with it via other matching parts.
	/// </summary>
	/// <param name="dontCheckRotationFlip">
	/// If false, all parts with matching type IDs will be returned, even if their rotations or flips differ.
	/// If true and the specified part's SelectionTypeByRotation is true, then only those parts with both matching type IDs and matching rotations will be returned.
	/// </param>
	/// <param name="exactType">If true, only parts of the exact same type will be selected.</param>
	public IEnumerable<TPart> GetContiguousPartsMatchingSelection(TPart selectedPart, bool dontCheckRotationFlip, bool exactType)
	{
		if (selectedPart == null)
		{
			throw new ArgumentNullException("selectedPart");
		}
		ID<PartRules> idToMatch = (exactType ? selectedPart.Rules.ID : (selectedPart.Rules.SelectionTypeID ?? selectedPart.Rules.ID));
		using TempHashSet<TPart> checkedParts = TempHashSet<TPart>.Alloc();
		checkedParts.Add(selectedPart);
		using TempQueue<TPart> queue = TempQueue<TPart>.Alloc();
		queue.Enqueue(selectedPart);
		while (queue.Count > 0)
		{
			TPart fromPart = queue.Dequeue();
			foreach (TPart adjPart in GetAdjacentParts(fromPart.PhysicalRect, PartRectType.Physical))
			{
				if (checkedParts.Add(adjPart))
				{
					ID<PartRules> partID = (exactType ? adjPart.Rules.ID : (adjPart.Rules.SelectionTypeID ?? adjPart.Rules.ID));
					if (adjPart != selectedPart && partID == idToMatch && (dontCheckRotationFlip || !selectedPart.Rules.SelectionTypeByRotation || CheckPartRotationFlipMatch(selectedPart, adjPart)))
					{
						yield return adjPart;
						queue.Enqueue(adjPart);
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns whether adding the specified new part to the ship would keep the ship contiguous.
	/// </summary>
	public bool IsNewPartContiguous(PartInfo newPart)
	{
		if (Count == 0)
		{
			return true;
		}
		AdjacencyFlags allowedAdj = newPart.Rules.GetAllowedContiguity(newPart.Rotation, newPart.FlipX);
		foreach (var item in newPart.PhysicalRect.GetAdjacentCellsWithAdjacency(allowedAdj))
		{
			IntVector2 cell = item.Cell;
			AdjacencyFlags adj = item.Adjacency;
			TPart adjPart = this[cell, PartRectType.Physical];
			if (adjPart != null)
			{
				AdjacencyFlags oppositeAdj = adjPart.Rules.GetAllowedContiguity(Mathx.Wrap(adjPart.Rotation + 2, 4), adjPart.FlipX);
				if ((adj & oppositeAdj) != 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Gets the world-relative bounding circle of these parts, extended by the specified amount (in ship-scaled units).
	/// </summary>
	public Circle GetWorldBoundingCircle(float extend)
	{
		return new Circle(WorldCenter, GetWorldBoundingRadius(extend));
	}

	/// <summary>
	/// Gets the world-relative bounding radius of these parts, extended by the specified amount.
	/// </summary>
	public float GetWorldBoundingRadius(float extend)
	{
		return (BoundingRadius + extend) * Ship.UniformScale;
	}

	/// <summary>
	/// Returns the parts that are mirrors to the specified part according to the current mirror settings.
	/// </summary>
	public IEnumerable<TPart> GetMirroredParts(TPart part, MirrorClass mirrorClass, bool allowDuplicates = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		foreach (var mirroredPartsAxis in GetMirroredPartsAxes(part, mirrorClass, allowDuplicates))
		{
			yield return mirroredPartsAxis.Part;
		}
	}

	/// <summary>
	/// Returns the parts that are mirrors to the specified part according to the current mirror settings.
	/// </summary>
	public IEnumerable<(TPart Part, MirrorAxis Mirror)> GetMirroredPartsAxes(TPart part, MirrorClass mirrorClass, bool allowDuplicates = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!Ship.Metadata.GetMirrorEnabled(mirrorClass))
		{
			yield break;
		}
		using TempHashSet<(PartInfo, MirrorAxis)> mirroredParts = TempHashSet<(PartInfo, MirrorAxis)>.Alloc();
		mirroredParts.Add((part, (MirrorAxis)0));
		using TempHashSet<PartInfo> returnedParts = (allowDuplicates ? null : TempHashSet<PartInfo>.Alloc());
		returnedParts?.Add(part);
		MirrorAxis axes = Ship.Metadata.GetMirrorAxis(mirrorClass);
		if ((axes & MirrorAxis.Vertical) != 0)
		{
			using TempList<(PartInfo, MirrorAxis)> toMirror = TempList<(PartInfo, MirrorAxis)>.Alloc(mirroredParts);
			foreach (var item in toMirror)
			{
				PartInfo pi = item.Item1;
				MirrorAxis axis = item.Item2;
				PartInfo piX = pi.MirrorX(Ship.Metadata.GetCenterlineX(mirrorClass));
				MirrorAxis newAxis = axis | MirrorAxis.Vertical;
				mirroredParts.Add((piX, newAxis));
				TPart partX = piX.GetPart(this, part.Rules.IgnoreRotationForMirroredSelection);
				if (partX != null && (returnedParts?.Add(partX) ?? true))
				{
					yield return (Part: partX, Mirror: newAxis);
				}
			}
		}
		if ((axes & MirrorAxis.Horizontal) != 0)
		{
			using TempList<(PartInfo, MirrorAxis)> toMirror = TempList<(PartInfo, MirrorAxis)>.Alloc(mirroredParts);
			foreach (var item2 in toMirror)
			{
				PartInfo pi2 = item2.Item1;
				MirrorAxis axis2 = item2.Item2;
				PartInfo piY = pi2.MirrorY(Ship.Metadata.GetCenterlineY(mirrorClass));
				MirrorAxis newAxis2 = axis2 | MirrorAxis.Horizontal;
				mirroredParts.Add((piY, newAxis2));
				TPart partY = piY.GetPart(this, part.Rules.IgnoreRotationForMirroredSelection);
				if (partY != null && (returnedParts?.Add(partY) ?? true))
				{
					yield return (Part: partY, Mirror: newAxis2);
				}
			}
		}
		if ((axes & MirrorAxis.DiagonalNESW) != 0)
		{
			using TempList<(PartInfo, MirrorAxis)> toMirror = TempList<(PartInfo, MirrorAxis)>.Alloc(mirroredParts);
			foreach (var item3 in toMirror)
			{
				PartInfo pi3 = item3.Item1;
				MirrorAxis axis3 = item3.Item2;
				PartInfo piNESW = pi3.MirrorNESW(Ship.Metadata.GetCenterlineNESW(mirrorClass));
				MirrorAxis newAxis3 = axis3 | MirrorAxis.DiagonalNESW;
				mirroredParts.Add((piNESW, newAxis3));
				TPart partNESW = piNESW.GetPart(this, part.Rules.IgnoreRotationForMirroredSelection);
				if (partNESW != null && (returnedParts?.Add(partNESW) ?? true))
				{
					yield return (Part: partNESW, Mirror: newAxis3);
				}
			}
		}
		if ((axes & MirrorAxis.DiagonalNWSE) == 0)
		{
			yield break;
		}
		using TempList<(PartInfo, MirrorAxis)> nwseItems = TempList<(PartInfo, MirrorAxis)>.Alloc(mirroredParts);
		foreach (var item4 in nwseItems)
		{
			PartInfo pi4 = item4.Item1;
			MirrorAxis axis4 = item4.Item2;
			PartInfo piNWSE = pi4.MirrorNWSE(Ship.Metadata.GetCenterlineNWSE(mirrorClass));
			MirrorAxis newAxis4 = axis4 | MirrorAxis.DiagonalNWSE;
			mirroredParts.Add((piNWSE, newAxis4));
			TPart partNWSE = piNWSE.GetPart(this, part.Rules.IgnoreRotationForMirroredSelection);
			if (partNWSE != null && (returnedParts?.Add(partNWSE) ?? true))
			{
				yield return (Part: partNWSE, Mirror: newAxis4);
			}
		}
	}

	/// <summary>
	/// Returns the mirrored pairs of the specified source and target pair.
	/// </summary>
	public IEnumerable<(TPart MirroredSource, TPart MirroredTarget)> GetMirroredSourceTargetPairs(TPart source, TPart target, MirrorClass mirrorClass)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		using TempDictionary<MirrorAxis, TPart> sources = TempDictionary<MirrorAxis, TPart>.Alloc();
		foreach (var (mirroredSource, axis) in GetMirroredPartsAxes(source, mirrorClass, allowDuplicates: true))
		{
			sources.Add(axis, mirroredSource);
		}
		using TempHashSet<(TPart, TPart)> pairs = TempHashSet<(TPart, TPart)>.Alloc();
		pairs.Add((source, target));
		foreach (var (mirroredTarget, axis2) in GetMirroredPartsAxes(target, mirrorClass, allowDuplicates: true))
		{
			if (sources.TryGetValue(axis2, out var mirroredSource2))
			{
				(TPart, TPart) pair = (mirroredSource2, mirroredTarget);
				if (pairs.Add(pair))
				{
					yield return pair;
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified internal cell exists virtually from the perspective of the specified external cell.
	/// </summary>
	public bool HasVirtualInternalCell(IntVector2 externalCell, IntVector2 internalCell, Predicate<TPart>? condition = null)
	{
		if (condition == null)
		{
			return _virtualInternalCells.ContainsKey((externalCell, internalCell));
		}
		if (_virtualInternalCells.TryGetValue((externalCell, internalCell), out List<TPart> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (condition(list[i]))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the ship-relative points defining this ship's current convex hull.
	/// </summary>
	public IReadOnlyList<IntVector2> GetLocalConvexHullPoints()
	{
		RefreshConvexHull();
		return _convexHull;
	}

	/// <summary>
	/// Fills the specified list with all of the ship-relative points defining this ship's current convex hull.
	/// </summary>
	public void GetLocalConvexHullPoints(List<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		RefreshConvexHull();
		for (int i = 0; i < _convexHull.Count; i++)
		{
			points.Add(_convexHull[i]);
		}
	}

	/// <summary>
	/// Fills the specified list with all of the world-relative points defining this ship's current convex hull.
	/// </summary>
	public void GetWorldConvexHullPoints(List<Vector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		RefreshConvexHull();
		for (int i = 0; i < _convexHull.Count; i++)
		{
			points.Add(Ship.DetTransformPointToWorld(_convexHull[i]));
		}
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified ship-relative axis.
	/// </summary>
	public Range<float> GetLocalConvexHullExtents(Vector2 localAxisNormal)
	{
		RefreshConvexHull();
		if (_convexHull.Count > 0)
		{
			float min = float.PositiveInfinity;
			float max = float.NegativeInfinity;
			for (int i = 0; i < _convexHull.Count; i++)
			{
				float f = ((Vector2)_convexHull[i]).Dot(in localAxisNormal);
				min = Mathx.Min(min, f);
				max = Mathx.Max(max, f);
			}
			return new Range<float>(min, max);
		}
		return new Range<float>(0f);
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified ship-relative axis.
	/// </summary>
	public Range<float> GetLocalConvexHullExtents(Direction localAxis)
	{
		return GetLocalConvexHullExtents(Vector2.FromAngle(localAxis));
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified deterministic world-relative axis.
	/// </summary>
	public Range<float> GetDetWorldConvexHullExtents(Vector2 worldAxisNormal)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(worldAxisNormal.RotateAroundOrigin(0f - (float)Ship.DetRotation));
		float offset = Ship.DetLocation.ScalarProjectOnto(in worldAxisNormal);
		return new Range<float>(offset + localExtents.Min * Ship.WorldUniformScale, offset + localExtents.Max * Ship.WorldUniformScale);
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified deterministic world-relative axis.
	/// </summary>
	public Range<float> GetDetWorldConvexHullExtents(Direction worldAxis)
	{
		return GetDetWorldConvexHullExtents(Vector2.FromAngle(worldAxis));
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified world-relative axis.
	/// </summary>
	public Range<float> GetWorldConvexHullExtents(Vector2 worldAxisNormal)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(worldAxisNormal.RotateAroundOrigin(0f - (float)Ship.Rotation));
		float offset = Ship.Location.ScalarProjectOnto(in worldAxisNormal);
		return new Range<float>(offset + localExtents.Min * Ship.WorldUniformScale, offset + localExtents.Max * Ship.WorldUniformScale);
	}

	/// <summary>
	/// Returns the min and max convex hull extends along the specified world-relative axis.
	/// </summary>
	public Range<float> GetWorldConvexHullExtents(Direction worldAxis)
	{
		return GetWorldConvexHullExtents(Vector2.FromAngle(worldAxis));
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified ship-relative axis.
	/// </summary>
	public float GetLocalConvexHullWidth(Vector2 localAxisNormal)
	{
		Range<float> extents = GetLocalConvexHullExtents(localAxisNormal);
		return Mathx.Max(extents.Max - extents.Min, 0f);
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified ship-relative axis.
	/// </summary>
	public float GetLocalConvexHullWidth(Direction localAxis)
	{
		return GetLocalConvexHullWidth(Vector2.FromAngle(localAxis));
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified deterministic world-relative axis.
	/// </summary>
	public float GetDetWorldConvexHullWidth(Vector2 worldAxisNormal)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(worldAxisNormal.RotateAroundOrigin(0f - (float)Ship.DetRotation));
		return Mathx.Max(localExtents.Max - localExtents.Min, 0f) * Ship.WorldUniformScale;
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified deterministic world-relative axis.
	/// </summary>
	public float GetDetWorldConvexHullWidth(Direction worldAxis)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(Ship.DetTransformRotationFromWorld(worldAxis));
		return Mathx.Max(localExtents.Max - localExtents.Min, 0f) * Ship.WorldUniformScale;
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified world-relative axis.
	/// </summary>
	public float GetWorldConvexHullWidth(Vector2 worldAxisNormal)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(worldAxisNormal.RotateAroundOrigin(0f - (float)Ship.Rotation));
		return Mathx.Max(localExtents.Max - localExtents.Min, 0f) * Ship.WorldUniformScale;
	}

	/// <summary>
	/// Returns the width of this ship's convex hull along the specified world-relative axis.
	/// </summary>
	public float GetWorldConvexHullWidth(Direction worldAxis)
	{
		Range<float> localExtents = GetLocalConvexHullExtents(Ship.TransformRotationFromWorld(worldAxis));
		return Mathx.Max(localExtents.Max - localExtents.Min, 0f) * Ship.WorldUniformScale;
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetLocalConvexHullTangents(Vector2 localPoint, float localBuffer = 0f)
	{
		Vector2 nearLocalVertex;
		Vector2 farLocalVertex;
		return GetLocalConvexHullTangents(localPoint, out nearLocalVertex, out farLocalVertex, localBuffer);
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetLocalConvexHullTangents(Vector2 localPoint, out Vector2 nearLocalVertex, out Vector2 farLocalVertex, float localBuffer = 0f)
	{
		if (GetLocalConvexHullTangentPoints(localPoint, out nearLocalVertex, out farLocalVertex))
		{
			if (localBuffer.Equals(0f))
			{
				return Arc.FromEdges(localPoint.DirectionTo(in nearLocalVertex), localPoint.DirectionTo(in farLocalVertex));
			}
			Direction? nearEdgeTangent = Arc.GetNearEdgeTangent(in localPoint, new Circle(in nearLocalVertex, localBuffer));
			if (nearEdgeTangent.HasValue)
			{
				Direction nearTangent = nearEdgeTangent.GetValueOrDefault();
				nearEdgeTangent = Arc.GetFarEdgeTangent(in localPoint, new Circle(in farLocalVertex, localBuffer));
				if (nearEdgeTangent.HasValue)
				{
					Direction farTangent = nearEdgeTangent.GetValueOrDefault();
					return Arc.FromEdges(nearTangent, farTangent);
				}
				return null;
			}
			return null;
		}
		return null;
	}

	/// <summary>
	/// Outputs the points corresponding to the minimum and maximum tangents from the specified point to the convex hull of this ship.
	/// </summary>
	/// <returns>False if the specified point is within this ship's convex hull.</returns>
	public bool GetLocalConvexHullTangentPoints(Vector2 localPoint, out Vector2 nearPoint, out Vector2 farPoint)
	{
		RefreshConvexHull();
		if (_convexHull.Count == 0)
		{
			nearPoint = default;
			farPoint = default;
			return false;
		}
		TempList<IntVector2>? convexHull = _convexHull;
		Vector2 prevV = convexHull[convexHull.Count - 1];
		TempList<IntVector2>? convexHull2 = _convexHull;
		bool prevIsRight = _IsLocalPointRightOf(convexHull2[convexHull2.Count - 2], prevV);
		bool foundNear = false;
		bool foundFar = false;
		nearPoint = default;
		farPoint = default;
		for (int i = 0; i < _convexHull.Count; i++)
		{
			Vector2 curV = _convexHull[i];
			bool curIsRight = _IsLocalPointRightOf(prevV, curV);
			if (prevIsRight && !curIsRight)
			{
				foundFar = true;
				farPoint = prevV;
			}
			if (!prevIsRight & curIsRight)
			{
				foundNear = true;
				nearPoint = prevV;
			}
			prevV = curV;
			prevIsRight = curIsRight;
		}
		return foundNear & foundFar;
		bool _IsLocalPointRightOf(Vector2 p1, Vector2 p2)
		{
			return (localPoint - p1).Dot((p2 - p1).Perp()) > 0f;
		}
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetDetWorldConvexHullTangents(Vector2 worldPoint, float worldBuffer = 0f)
	{
		Vector2 localPoint = Ship.DetTransformPointFromWorld(worldPoint);
		Arc? localArc = GetLocalConvexHullTangents(localPoint, worldBuffer / Ship.WorldUniformScale);
		if (localArc.HasValue)
		{
			Arc worldArc = localArc.GetValueOrDefault();
			worldArc.NearEdge = Ship.DetTransformRotationToWorld(worldArc.NearEdge);
			return Arc.CenteredOn(worldArc.Center, worldArc.Width);
		}
		return null;
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetDetWorldConvexHullTangents(Vector2 worldPoint, out Vector2 nearWorldVertex, out Vector2 farWorldVertex, float worldBuffer = 0f)
	{
		Vector2 localPoint = Ship.DetTransformPointFromWorld(worldPoint);
		Arc? localArc = GetLocalConvexHullTangents(localPoint, out var nearLocalVertex, out var farLocalVertex, worldBuffer / Ship.WorldUniformScale);
		if (localArc.HasValue)
		{
			Arc worldArc = localArc.GetValueOrDefault();
			worldArc.NearEdge = Ship.DetTransformRotationToWorld(worldArc.NearEdge);
			nearWorldVertex = Ship.DetTransformPointToWorld(nearLocalVertex);
			farWorldVertex = Ship.DetTransformPointToWorld(farLocalVertex);
			return Arc.CenteredOn(worldArc.Center, worldArc.Width);
		}
		nearWorldVertex = default;
		farWorldVertex = default;
		return null;
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetWorldConvexHullTangents(Vector2 worldPoint, float worldBuffer = 0f)
	{
		Vector2 localPoint = Ship.TransformPointFromWorld(worldPoint);
		Arc? localArc = GetLocalConvexHullTangents(localPoint, worldBuffer / Ship.WorldUniformScale);
		if (localArc.HasValue)
		{
			Arc worldArc = localArc.GetValueOrDefault();
			worldArc.NearEdge = Ship.TransformRotationToWorld(worldArc.NearEdge);
			return Arc.CenteredOn(worldArc.Center, worldArc.Width);
		}
		return null;
	}

	/// <summary>
	/// Returns an arc describing the maximum tangents from the specified point to the convex hull of this ship,
	/// or null if the specified point is within this ship's convex hull.
	/// </summary>
	public Arc? GetWorldConvexHullTangents(Vector2 worldPoint, out Vector2 nearWorldVertex, out Vector2 farWorldVertex, float worldBuffer = 0f)
	{
		Vector2 localPoint = Ship.TransformPointFromWorld(worldPoint);
		Arc? localArc = GetLocalConvexHullTangents(localPoint, out var nearLocalVertex, out var farLocalVertex, worldBuffer / Ship.WorldUniformScale);
		if (localArc.HasValue)
		{
			Arc worldArc = localArc.GetValueOrDefault();
			worldArc.NearEdge = Ship.TransformRotationToWorld(worldArc.NearEdge);
			nearWorldVertex = Ship.TransformPointToWorld(nearLocalVertex);
			farWorldVertex = Ship.TransformPointToWorld(farLocalVertex);
			return Arc.CenteredOn(worldArc.Center, worldArc.Width);
		}
		nearWorldVertex = default;
		farWorldVertex = default;
		return null;
	}

	/// <summary>
	/// Returns whether the convex hull of this ship intersects with the specified ship-relative circle.
	/// </summary>
	public bool LocalConvexHullIntersectsWith(Circle localCircle)
	{
		RefreshConvexHull();
		if (_convexHull.Count == 0)
		{
			return false;
		}
		float rr = localCircle.Radius.Squared();
		TempList<IntVector2>? convexHull = _convexHull;
		Vector2 v1 = convexHull[convexHull.Count - 1];
		for (int i = 0; i < _convexHull.Count; i++)
		{
			Vector2 v2 = _convexHull[i];
			Vector2 perpDelta = (v1 - v2).Perp();
			float dd = (localCircle.Center - v1).SignedScalarProjectOntoSquared(in perpDelta);
			if (dd > rr)
			{
				return false;
			}
			v1 = v2;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the convex hull of this ship intersects with the specified deterministic world-relative circle.
	/// </summary>
	public bool DetWorldConvexHullIntersectsWith(Circle worldCircle)
	{
		Circle localCircle = Ship.DetTransformShapeFromWorld(worldCircle);
		return LocalConvexHullIntersectsWith(localCircle);
	}

	/// <summary>
	/// Returns whether the convex hull of this ship intersects with the specified world-relative circle.
	/// </summary>
	public bool WorldConvexHullIntersectsWith(Circle worldCircle)
	{
		Circle localCircle = Ship.TransformShapeFromWorld(worldCircle);
		return LocalConvexHullIntersectsWith(localCircle);
	}

	/// <summary>
	/// Returns the deterministic world-relative separation between this ship's convex hull and the specified other ship's convex hull.
	/// </summary>
	public float GetDetWorldConvexHullSeparation(CommonBasePartsManager<TPart> otherParts)
	{
		Vector2 nrml = (otherParts.DetWorldCenter - DetWorldCenter).Normalize();
		Range<float> ourExtents = GetDetWorldConvexHullExtents(nrml);
		Range<float> theirExtents = otherParts.GetDetWorldConvexHullExtents(nrml);
		if (ourExtents.Max < theirExtents.Min)
		{
			return theirExtents.Min - ourExtents.Max;
		}
		if (ourExtents.Min > theirExtents.Max)
		{
			return ourExtents.Min - theirExtents.Max;
		}
		return 0f;
	}

	public void ForceUpdateBounds()
	{
		UpdateBoundingCircle();
	}

	/// <summary>
	/// Compares the specified parts to determine a consistent ordering.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int CompareParts(TPart? p1, TPart? p2)
	{
		if (p1 == null)
		{
			return (p2 != null) ? 1 : 0;
		}
		if (p2 == null)
		{
			return -1;
		}
		int ret = p1.Location.X.CompareTo(p2.Location.X);
		if (ret == 0)
		{
			return p1.Location.Y.CompareTo(p2.Location.Y);
		}
		return ret;
	}

	private void MarkBoundingCircleDirty()
	{
		if (Sim == null)
		{
			_cachedBoundingCircle = null;
			_cachedWorldCircle = null;
			_cachedWorldCenter = null;
		}
		else if (!_isBoundingCircleDirty)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				UpdateBoundingCircle();
			});
			_isBoundingCircleDirty = true;
		}
	}

	private Circle? UpdateBoundingCircle()
	{
		if (!_isBoundingCircleDirty && _cachedBoundingCircle.HasValue)
		{
			return _cachedBoundingCircle;
		}
		_cachedBoundingCircle = CalculateBoundingCircle();
		_cachedWorldCircle = null;
		_cachedWorldCenter = null;
		_isBoundingCircleDirty = false;
		BoundingCircleChanged?.Invoke(this, EventArgs.Empty);
		return _cachedBoundingCircle;
	}

	/// <summary>
	/// Returns the prohibit count for the specified cell.
	/// </summary>
	private int GetProhibitCount(ID<ProhibitCategory> category, IntVector2 cell)
	{
		_prohibitCounts.TryGetValue((category, cell), out var count);
		return count;
	}

	/// <summary>
	/// Increments the prohibit count of the specified cell by one.
	/// </summary>
	private void IncrementProhibitCount(ID<ProhibitCategory> category, IntVector2 cell)
	{
		(ID<ProhibitCategory>, IntVector2) key = (category, cell);
		_prohibitCounts.TryGetValue(key, out var prevCount);
		_prohibitCounts[key] = prevCount + 1;
		if (prevCount == 0)
		{
			ProhibitedCellAdded?.Invoke(category, cell);
		}
	}

	/// <summary>
	/// Decrements the prohibit count of the specified cell by one.
	/// </summary>
	private void DecrementProhibitCount(ID<ProhibitCategory> category, IntVector2 cell)
	{
		(ID<ProhibitCategory>, IntVector2) key = (category, cell);
		_prohibitCounts.TryGetValue(key, out var prevCount);
		if (prevCount > 1)
		{
			_prohibitCounts[key] = prevCount - 1;
		}
		else
		{
			_prohibitCounts.Remove(key);
		}
		if (prevCount == 1)
		{
			ProhibitedCellRemoved?.Invoke(category, cell);
		}
	}

	/// <summary>
	/// Calculates and returns the current bounding rect.
	/// </summary>
	private IntRect? CalculateBoundingRect()
	{
		IntRect? ret = null;
		foreach (TPart part in _orderedParts)
		{
			ret = ((!ret.HasValue) ? new IntRect?(part.Rect) : new IntRect?(IntRect.BoundRects(ret.GetValueOrDefault(), part.Rect)));
		}
		return ret;
	}

	/// <summary>
	/// Calculates and returns the current bounding circle.
	/// </summary>
	private Circle? CalculateBoundingCircle()
	{
		if (Count == 0)
		{
			return null;
		}
		RefreshConvexHull();
		using TempList<Vector2> points = TempList<Vector2>.Alloc();
		for (int i = 0; i < _convexHull.Count; i++)
		{
			points.Add(_convexHull[i]);
		}
		return Circle.BoundPoints(points);
	}

	/// <summary>
	/// Calculates and returns the current diagonal bounds.
	/// </summary>
	private IntRect? CalculateDiagonalBounds()
	{
		if (_orderedParts.Count == 0)
		{
			return null;
		}
		int minNW = int.MaxValue;
		int minNE = int.MaxValue;
		int maxSW = int.MinValue;
		int maxSE = int.MinValue;
		foreach (TPart part in _orderedParts)
		{
			IntRect r = part.Rect;
			int nw = r.Top + r.Left;
			int ne = r.Top - r.Right;
			int sw = r.Bottom - r.Left;
			int se = r.Bottom + r.Right;
			minNW = Mathx.Min(minNW, nw);
			minNE = Mathx.Min(minNE, ne);
			maxSW = Mathx.Max(maxSW, sw);
			maxSE = Mathx.Max(maxSE, se);
		}
		return IntRect.FromEdges((minNW - 1) / 2, (minNE - 1) / 2, (maxSE + 1) / 2, (maxSW + 1) / 2);
	}

	/// <summary>
	/// Recalculates the convex hull if necessary.
	/// </summary>
	[MemberNotNull("_convexHull")]
	private void RefreshConvexHull()
	{
		if (_convexHull != null)
		{
			return;
		}
		lock (this)
		{
			if (_convexHull == null)
			{
				_convexHull = _CalculateConvexHull();
			}
		}
		TempList<IntVector2> _CalculateConvexHull()
		{
			using TempList<IntVector2> points = TempList<IntVector2>.Alloc();
			GetBoundingPoints(points);
			points.Sort();
			TempList<IntVector2> newHull = TempList<IntVector2>.Alloc();
			if (points.Count > 0)
			{
				for (int i = 0; i < points.Count; i++)
				{
					while (newHull.Count >= 2)
					{
						if (_Cross(newHull[newHull.Count - 2], newHull[newHull.Count - 1], points[i]) > 0)
						{
							break;
						}
						newHull.RemoveAt(newHull.Count - 1);
					}
					newHull.Add(points[i]);
				}
				int stop = newHull.Count;
				for (int i2 = points.Count - 2; i2 >= 0; i2--)
				{
					while (newHull.Count > stop)
					{
						if (_Cross(newHull[newHull.Count - 2], newHull[newHull.Count - 1], points[i2]) > 0)
						{
							break;
						}
						newHull.RemoveAt(newHull.Count - 1);
					}
					newHull.Add(points[i2]);
				}
				newHull.RemoveAt(newHull.Count - 1);
			}
			return newHull;
		}
		static int _Cross(IntVector2 o, IntVector2 a, IntVector2 b)
		{
			return (a - o).Cross(b - o);
		}
	}

	/// <summary>
	/// Returns the points used to create the bounding circle.
	/// </summary>
	private void GetBoundingPoints(List<IntVector2> points)
	{
		int count = _orderedParts.Count;
		for (int i = 0; i < count; i++)
		{
			TPart part = _orderedParts[i];
			IntRect r = part.GetRect(part.Rules.BoundingRectType);
			IntVector2 tl = r.TopLeft;
			if (_IsEmpty(tl.X - 1, tl.Y - 1) && _IsEmpty(tl.X - 1, tl.Y) && _IsEmpty(tl.X, tl.Y - 1))
			{
				points.Add(tl);
			}
			IntVector2 tr = r.TopRight;
			if (_IsEmpty(tr.X, tr.Y - 1) && _IsEmpty(tr.X, tr.Y) && _IsEmpty(tr.X - 1, tr.Y - 1))
			{
				points.Add(tr);
			}
			IntVector2 bl = r.BottomLeft;
			if (_IsEmpty(bl.X - 1, bl.Y) && _IsEmpty(bl.X - 1, bl.Y - 1) && _IsEmpty(bl.X, bl.Y))
			{
				points.Add(bl);
			}
			IntVector2 br = r.BottomRight;
			if (_IsEmpty(br.X, br.Y) && _IsEmpty(br.X, br.Y - 1) && _IsEmpty(br.X - 1, br.Y))
			{
				points.Add(br);
			}
		}
		bool _IsEmpty(int x, int y)
		{
			TPart part2 = this[x, y];
			if (part2 != null)
			{
				return !part2.GetRect(part2.Rules.BoundingRectType).Contains(new IntVector2(x, y));
			}
			return true;
		}
	}

	/// <summary>
	/// Adds the specified part to this manager at the specified location and rotation.
	/// </summary>
	protected void AddPart(TPart part, Action? onAddedBeforeEvents = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		bool isDoingTempLightweightUpdate = IsDoingTempLightweightUpdate();
		if (part.Ship != null && !isDoingTempLightweightUpdate)
		{
			throw new InvalidOperationException("The specified part already belongs to a ship.");
		}
		PartAdding?.Invoke(part);
		PartsChanging?.Invoke(this, EventArgs.Empty);
		int index = ~_orderedParts.BinarySearch(part, PartComparer<TPart>.Instance);
		_orderedParts.Insert(index, part);
		foreach (IntVector2 cell in part.GetCells())
		{
			_partsByCell.Add(cell, part);
		}
		foreach (ID<PartCategory> category in part.Rules.TypeCategories)
		{
			if (!_partsByCategory.TryGetValue(category, out HashSet<TPart> set))
			{
				_partsByCategory.Add(category, set = new HashSet<TPart>());
			}
			set.Add(part);
		}
		foreach (var prohibitRect in part.Rules.ProhibitRects)
		{
			ID<ProhibitCategory> cat = prohibitRect.Category;
			IntRect r = prohibitRect.Rect;
			IntRect transformed = part.Rules.GetShipRelativeRect(r, part.Location, part.Rotation, part.FlipX);
			for (int y = transformed.Top; y < transformed.Bottom; y++)
			{
				for (int x = transformed.Left; x < transformed.Right; x++)
				{
					IntVector2 cell2 = new IntVector2(x, y);
					IncrementProhibitCount(cat, cell2);
				}
			}
		}
		TotalMoneyValue += part.Rules.Cost;
		TotalCrewCapacity += part.Rules.CrewCapacity;
		CommandPointsUsed += part.Rules.CommandPointsUsed;
		CommandPointsProvided += part.Rules.CommandPointsProvided;
		((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)part).Ship = Ship;
		if (!isDoingTempLightweightUpdate)
		{
			AddArbitraryMass(part.Mass);
			int treeKey = _partsTree.AddGetKey(part, part.Rect);
			_partsTreeKeys.Add(part, treeKey);
			_convexHull?.Dispose();
			_convexHull = null;
			_cachedBoundingRect = null;
			MarkBoundingCircleDirty();
			_cachedDiagonalBounds = null;
			if (part.Rules.VirtualInternalCells != null && !(part is Part { IsUnderConstruction: not false }))
			{
				VirtualInternalCell[] virtualInternalCells = part.Rules.VirtualInternalCells;
				for (int i = 0; i < virtualInternalCells.Length; i++)
				{
					VirtualInternalCell vic = virtualInternalCells[i];
					IntVector2 externalCell = part.Rules.GetShipRelativeCell(vic.ExternalCell, part.Location, part.Rotation, part.FlipX);
					IntVector2 internalCell = part.Rules.GetShipRelativeCell(vic.InternalCell, part.Location, part.Rotation, part.FlipX);
					(IntVector2, IntVector2) key = (externalCell, internalCell);
					if (!_virtualInternalCells.TryGetValue(key, out List<TPart> list))
					{
						_virtualInternalCells.Add(key, list = new List<TPart>());
					}
					list.Add(part);
				}
			}
		}
		onAddedBeforeEvents?.Invoke();
		PartAdded?.Invoke(part);
		PartsChanged?.Invoke(this, EventArgs.Empty);
		if (isDoingTempLightweightUpdate)
		{
			return;
		}
		foreach (TPart adjPart in GetAdjacentParts(part.Rect, PartRectType.Normal, AdjacencyFlags.All))
		{
			((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)adjPart).OnAdjacentPartAdded((CommonBasePart)part);
		}
	}

	/// <summary>
	/// Removes the specified part from this manager.
	/// </summary>
	protected void RemovePart(TPart part, in PartReplacementInfo? replacingWith = null, Action? onRemovedBeforeEvents = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		bool isDoingTempLightweightUpdate = IsDoingTempLightweightUpdate();
		if (part.Ship != Ship && !isDoingTempLightweightUpdate)
		{
			throw new InvalidOperationException("The specified part does not belong to the ship.");
		}
		PartRemoving?.Invoke(this, new PartRemovalArgs<TPart>(part, replacingWith));
		PartsChanging?.Invoke(this, EventArgs.Empty);
		TotalMoneyValue -= part.Rules.Cost;
		TotalCrewCapacity -= part.Rules.CrewCapacity;
		CommandPointsUsed -= part.Rules.CommandPointsUsed;
		CommandPointsProvided -= part.Rules.CommandPointsProvided;
		foreach (ID<PartCategory> category in part.Rules.TypeCategories)
		{
			_partsByCategory[category].Remove(part);
		}
		foreach (IntVector2 cell in part.GetCells())
		{
			_partsByCell.Remove(cell);
		}
		foreach (var prohibitRect in part.Rules.ProhibitRects)
		{
			ID<ProhibitCategory> cat = prohibitRect.Category;
			IntRect r = prohibitRect.Rect;
			IntRect transformed = part.Rules.GetShipRelativeRect(r, part.Location, part.Rotation, part.FlipX);
			for (int y = transformed.Top; y < transformed.Bottom; y++)
			{
				for (int x = transformed.Left; x < transformed.Right; x++)
				{
					IntVector2 cell2 = new IntVector2(x, y);
					DecrementProhibitCount(cat, cell2);
				}
			}
		}
		int index = _orderedParts.BinarySearch(part, PartComparer<TPart>.Instance);
		_orderedParts.RemoveAt(index);
		if (!isDoingTempLightweightUpdate)
		{
			AddArbitraryMass(0f - part.Mass);
			int treeKey = _partsTreeKeys[part];
			_partsTreeKeys.Remove(part);
			_partsTree.Remove(treeKey);
			_convexHull?.Dispose();
			_convexHull = null;
			_cachedBoundingRect = null;
			MarkBoundingCircleDirty();
			_cachedDiagonalBounds = null;
			if (part.Rules.VirtualInternalCells != null && !(part is Part { IsUnderConstruction: not false }))
			{
				VirtualInternalCell[] virtualInternalCells = part.Rules.VirtualInternalCells;
				for (int i = 0; i < virtualInternalCells.Length; i++)
				{
					VirtualInternalCell vic = virtualInternalCells[i];
					IntVector2 externalCell = part.Rules.GetShipRelativeCell(vic.ExternalCell, part.Location, part.Rotation, part.FlipX);
					IntVector2 internalCell = part.Rules.GetShipRelativeCell(vic.InternalCell, part.Location, part.Rotation, part.FlipX);
					(IntVector2, IntVector2) key = (externalCell, internalCell);
					List<TPart> list = _virtualInternalCells[key];
					bool removed = list.Remove(part);
					if (list.Count == 0)
					{
						_virtualInternalCells.Remove(key);
					}
				}
			}
		}
		if (part.Ship == Ship)
		{
			((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)part).Ship = null;
		}
		onRemovedBeforeEvents?.Invoke();
		if (!isDoingTempLightweightUpdate)
		{
			foreach (TPart adjPart in GetAdjacentParts(part.Rect, PartRectType.Normal, AdjacencyFlags.All))
			{
				((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)adjPart).OnAdjacentPartRemoved((CommonBasePart)part);
			}
		}
		PartRemoved?.Invoke(part);
		PartsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns whether a temporary "lightweight" update is being done that will shortly be reversed.
	/// </summary>
	protected virtual bool IsDoingTempLightweightUpdate()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified parts having matching rotations for selection purposes.
	/// </summary>
	private static bool CheckPartRotationFlipMatch(TPart part1, TPart part2)
	{
		int[] selectionTypeRotations = part1.Rules.SelectionTypeRotations;
		foreach (int r1 in selectionTypeRotations)
		{
			int rr1 = Mathx.Wrap(part1.Rotation + r1, 4);
			int[] selectionTypeRotations2 = part2.Rules.SelectionTypeRotations;
			foreach (int r2 in selectionTypeRotations2)
			{
				int rr2 = Mathx.Wrap(part2.Rotation + r2, 4);
				if (rr1 == rr2 && part1.FlipX == part2.FlipX)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Called when the ship's world transform has changed.
	/// </summary>
	private void OnWorldTransformChanged(object? sender, EventArgs e)
	{
		_cachedWorldCenter = null;
		_cachedWorldCircle = null;
	}

	/// <summary>
	/// Called when the ship becomes activated.
	/// </summary>
	private void OnShipActivated(object? sender, EventArgs e)
	{
		Ship.PartNetworks.BeginBatchOperation();
		foreach (TPart part in _orderedParts)
		{
			((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)part).OnShipActivated();
		}
		Ship.PartNetworks.EndBatchOperation();
	}

	/// <summary>
	/// Called when the ship becomes deactivated.
	/// </summary>
	private void OnShipDeactivated(object? sender, EventArgs e)
	{
		Ship.PartNetworks.BeginBatchOperation();
		foreach (TPart part in _orderedParts)
		{
			((CommonBasePartsManager<CommonBasePart>.ICommonBasePartMembers)part).OnShipDeactivated();
		}
		Ship.PartNetworks.EndBatchOperation();
	}
}
