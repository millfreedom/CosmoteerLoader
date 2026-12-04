using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Manages the decals for a particular decal layer.
/// </summary>
internal class DecalsManager : SimpleShipComponent, IEnumerable<Decal>, IEnumerable
{
	/// <summary>
	/// Manages the state of a single decal.
	/// </summary>
	private class DecalState
	{
		public readonly Decal Decal;

		public ManagedPrimitive<Quad>? Primitive;

		public DecalState(Decal decal)
		{
			Decal = decal;
		}
	}

	private readonly Dictionary<IntVector2, DecalState> _decalsByCell = new Dictionary<IntVector2, DecalState>();

	private readonly SortedDictionary<IntVector2, DecalState> _decalsByTopLeft = new SortedDictionary<IntVector2, DecalState>();

	private readonly GeoTree<DecalState, Rect> _decalsTree = new GeoTree<DecalState, Rect>();

	private readonly Dictionary<DecalState, int> _decalsTreeKeys = new Dictionary<DecalState, int>();

	private readonly PrimitiveManager<Quad>[] _decalQuads;

	/// <summary>
	/// Gets the ship's roof rules.
	/// </summary>
	public ShipRoofRules Rules => Ship.Rules.Roofs;

	/// <summary>
	/// Gets the decal at the specified location, or null if there is no decal at that location.
	/// </summary>
	public Decal? this[IntVector2 loc]
	{
		get
		{
			if (_decalsByCell.TryGetValue(loc, out DecalState ds))
			{
				return ds.Decal;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the decal at the specified location, or null if there is no decal at that location.
	/// </summary>
	public Decal? this[int x, int y] => this[new IntVector2(x, y)];

	/// <summary>
	/// Gets the number of decals in this layer.
	/// </summary>
	public int Count => _decalsByTopLeft.Count;

	/// <summary>
	/// Invoked immediately before a decal is added to this manager.
	/// </summary>
	public event Action<Decal>? DecalAdding;

	/// <summary>
	/// Invoked immediately after a decal is added to this manager.
	/// </summary>
	public event Action<Decal>? DecalAdded;

	/// <summary>
	/// Invoked immediately before a decal is removed from this manager.
	/// </summary>
	public event Action<Decal>? DecalRemoving;

	/// <summary>
	/// Invoked immediately after a decal is removed from this manager.
	/// </summary>
	public event Action<Decal>? DecalRemoved;

	/// <summary>
	/// Invoked immediately before a decal is added to or removed from this manager.
	/// </summary>
	public event EventHandler<EventArgs>? DecalsChanging;

	/// <summary>
	/// Invoked immediately after a decal is added or removed from this manager.
	/// </summary>
	public event EventHandler<EventArgs>? DecalsChanged;

	/// <summary>
	/// Creates a new DecalsManager.
	/// </summary>
	/// <param name="decalQuads">The PrimitiveManager into which decal quads should be placed.</param>
	public DecalsManager(Ship ship, PrimitiveManager<Quad>[] decalQuads)
		: base(ship)
	{
		if (decalQuads == null)
		{
			throw new ArgumentNullException("decalQuads");
		}
		_decalQuads = decalQuads;
		ship.Parts.PartAdded += OnPartAdded;
		ship.Parts.PartRemoved += OnPartRemoved;
	}

	/// <summary>
	/// Removes all decals from this layer.
	/// </summary>
	public void Clear()
	{
		using TempList<IntVector2> toRemove = TempList<IntVector2>.Alloc();
		foreach (IntVector2 loc in _decalsByTopLeft.Keys)
		{
			toRemove.Add(loc);
		}
		foreach (IntVector2 loc2 in toRemove)
		{
			RemoveDecal(loc2);
		}
	}

	/// <summary>
	/// Returns an array of Decal[] objects describing the data to save for each decal.
	/// </summary>
	public Decal[] GetSaveData()
	{
		using TempList<Decal> decals = TempList<Decal>.Alloc();
		foreach (DecalState ds in _decalsByTopLeft.Values)
		{
			IntRect rect = ds.Decal.GetRect(Ship.Rules).Inflate(1);
			if (Ship.Parts.HasPartAt(rect) || Ship.BlueprintParts.HasPartAt(rect))
			{
				decals.Add(ds.Decal);
			}
		}
		return decals.ToArray();
	}

	/// <summary>
	/// Loads the specified array of decals as new decals on the ship.
	/// </summary>
	public void LoadSaveData(Decal[] decals, IntVector2 offset = default(IntVector2))
	{
		if (decals == null)
		{
			throw new ArgumentNullException("decals");
		}
		for (int i = 0; i < decals.Length; i++)
		{
			Decal d = decals[i];
			if (Rules.RoofDecals.ContainsKey(d.ID))
			{
				_AddDecal(d);
				continue;
			}
			Dictionary<ID<Decal>, Decal>? roofDecalUpgrades = Rules.RoofDecalUpgrades;
			if (roofDecalUpgrades != null && roofDecalUpgrades.TryGetValue(d.ID, out var upgrade))
			{
				Decal d2 = d;
				upgrade.UpgradeObsoleteDecal(ref d2);
				_AddDecal(d2);
			}
		}
		void _AddDecal(Decal decal)
		{
			decal.Location += offset;
			IntRect rect = decal.GetRect(Ship.Rules).Inflate(1);
			if (Ship.Parts.HasPartAt(rect) || Ship.BlueprintParts.HasPartAt(rect))
			{
				AddDecal(decal, replaceExisting: true);
			}
		}
	}

	/// <summary>
	/// Reads the current state of this ship component from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Decal[] decals = reader.ReadFromPath<Decal[]>("Decals");
		LoadSaveData(decals);
	}

	/// <summary>
	/// Writes the current state of this ship component to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Decals", GetSaveData());
	}

	/// <summary>
	/// Adds the specified decal to this layer.
	/// </summary>
	/// <param name="replaceExisting">If true, any existing decal(s) in that same location will be removed.</param>
	public void AddDecal(Decal decal, bool replaceExisting = false)
	{
		DecalAdding?.Invoke(decal);
		DecalsChanging?.Invoke(this, EventArgs.Empty);
		RoofDecalInfo info = Rules.RoofDecals[decal.ID];
		IntRect rect = new IntRect(in decal.Location, info.GetSize(decal.Rot0Size, decal.Rotation));
		DecalState ds = new DecalState(decal);
		if (Ship.Parts.HasPartAt(rect.Inflate(1, 1)))
		{
			CreatePrimitive(ds);
		}
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				IntVector2 cell = new IntVector2(x, y);
				if (replaceExisting)
				{
					RemoveDecal(cell);
				}
				_decalsByCell.Add(cell, ds);
			}
		}
		_decalsByTopLeft.Add(decal.Location, ds);
		int key = _decalsTree.AddGetKey(ds, rect);
		_decalsTreeKeys.Add(ds, key);
		DecalAdded?.Invoke(decal);
		DecalsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the existing decal at the specified location.
	/// </summary>
	/// <returns>Whether there was a decal at that location that was removed.</returns>
	public bool RemoveDecal(IntVector2 loc)
	{
		if (_decalsByCell.TryGetValue(loc, out DecalState ds))
		{
			DecalRemoving?.Invoke(ds.Decal);
			DecalsChanging?.Invoke(this, EventArgs.Empty);
			if (ds.Primitive != null)
			{
				ds.Primitive.Dispose();
				ds.Primitive = null;
			}
			RoofDecalInfo info = Rules.RoofDecals[ds.Decal.ID];
			IntRect rect = new IntRect(in ds.Decal.Location, info.GetSize(ds.Decal.Rot0Size, ds.Decal.Rotation));
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				for (int x = rect.Left; x < rect.Right; x++)
				{
					_decalsByCell.Remove(new IntVector2(x, y));
				}
			}
			_decalsByTopLeft.Remove(ds.Decal.Location);
			int key = _decalsTreeKeys[ds];
			_decalsTreeKeys.Remove(ds);
			_decalsTree.Remove(key);
			DecalRemoved?.Invoke(ds.Decal);
			DecalsChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Copies the decals in the specified DecalsManager to this DecalsManager.
	/// </summary>
	/// <param name="replaceExisting">If true, any existing decals in that same locations will be removed.</param>
	/// <param name="onlyNeeded">If true, only those decals that will actually be rendered on this ship will be copied.</param>
	public void CopyDecalsFrom(DecalsManager decals, bool replaceExisting = false, bool onlyNeeded = false)
	{
		if (onlyNeeded)
		{
			foreach (DecalState ds in decals._decalsByTopLeft.Values)
			{
				RoofDecalInfo info = Rules.RoofDecals[ds.Decal.ID];
				IntRect rect = new IntRect(in ds.Decal.Location, info.GetSize(ds.Decal.Rot0Size, ds.Decal.Rotation));
				if (Ship.Parts.HasPartAt(rect.Inflate(1, 1)))
				{
					AddDecal(ds.Decal, replaceExisting);
				}
			}
			return;
		}
		foreach (DecalState ds2 in decals._decalsByTopLeft.Values)
		{
			AddDecal(ds2.Decal, replaceExisting);
		}
	}

	/// <summary>
	/// Returns whether there is a decal at the specified location.
	/// </summary>
	public bool HasDecalAt(IntVector2 loc, Predicate<Decal>? condition = null)
	{
		if (_decalsByCell.TryGetValue(loc, out DecalState state))
		{
			return condition?.Invoke(state.Decal) ?? true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is a decal at the specified location.
	/// </summary>
	public bool HasDecalAt(int row, int column, Predicate<Decal>? condition = null)
	{
		return HasDecalAt(new IntVector2(row, column), condition);
	}

	/// <summary>
	/// Returns whether there are any decals the intersect with the specified rect.
	/// </summary>
	public bool HasDecalAt(IntRect rect, Predicate<Decal>? condition = null)
	{
		for (int x = rect.Left; x < rect.Right; x++)
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				if (HasDecalAt(x, y, condition))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified decal exists on this ship in its exact location and rotation.
	/// </summary>
	public bool HasExactDecal(Decal d)
	{
		if (_decalsByTopLeft.TryGetValue(d.Location, out DecalState existing))
		{
			return d == existing.Decal;
		}
		return false;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the decals in this layer.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the decals in this layer.
	/// </summary>
	public IEnumerator<Decal> GetEnumerator()
	{
		foreach (DecalState ds in _decalsByTopLeft.Values)
		{
			yield return ds.Decal;
		}
	}

	/// <summary>
	/// Returns the decal underneath the specified world-relative point, or null if there is no such decal.
	/// </summary>
	public Decal? GetDecalUnderWorldPoint(Vector2 worldPoint)
	{
		return GetDecalUnderShipPoint(Ship.TransformPointFromWorld(worldPoint));
	}

	/// <summary>
	/// Returns the decal underneath the specified ship-relative point, or null if there is no such decal.
	/// </summary>
	public Decal? GetDecalUnderShipPoint(Vector2 shipPoint)
	{
		return this[Cosmoteer.Ships.Ship.GetCellFromShipLoc(shipPoint)];
	}

	/// <summary>
	/// Returns whether any of the decals intersect with the specified ship-relative shape.
	/// </summary>
	public bool IntersectsWithLocalShape<T>(T localShape) where T : IShapeMethods<Rect>
	{
		return _decalsTree.HasIntersectsWith(localShape);
	}

	/// <summary>
	/// Returns all of the decals that intersect with the specified ship-relative shape.
	/// </summary>
	public IEnumerable<Decal> FindIntersectsWithLocalShape<T>(T localShape) where T : IShapeMethods<Rect>
	{
		return from geo in _decalsTree.FindIntersectsWith(localShape)
			select geo.Object.Decal;
	}

	/// <summary>
	/// Fills the specified collection with all of the decals that intersect with the specified ship-relative shape.
	/// </summary>
	public void FindIntersectsWithLocalShape<T>(T localShape, ICollection<Decal> found) where T : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<DecalState, Rect>> geos = TempList<Geo<DecalState, Rect>>.Alloc();
		_decalsTree.FindIntersectsWith(localShape, geos);
		for (int i = 0; i < geos.Count; i++)
		{
			found.Add(geos[i].Object.Decal);
		}
	}

	/// <summary>
	/// Returns whether any of the decals intersect with the specified world-relative shape.
	/// </summary>
	public bool IntersectsWithWorldShape<T>(T worldShape) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		return IntersectsWithLocalShape(localShape);
	}

	/// <summary>
	/// Returns all of the decals that intersect with the specified world-relative shape.
	/// </summary>
	public IEnumerable<Decal> FindIntersectsWithWorldShape<T>(T worldShape) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		return FindIntersectsWithLocalShape(localShape);
	}

	/// <summary>
	/// Fills the specified collection with all of the decals that intersect with the specified world-relative shape.
	/// </summary>
	public void FindIntersectsWithWorldShape<T>(T worldShape, ICollection<Decal> found) where T : IShape, IShapeMethods<Rect>
	{
		T localShape = Ship.TransformShapeFromWorld(worldShape);
		FindIntersectsWithLocalShape(localShape, found);
	}

	/// <summary>
	/// Returns all of the decals of the same type as the specified selected decal.
	/// </summary>
	/// <param name="dontCheckOrientation">If false, all decals with matching type will be returned, even if their rotations/flip differ.</param>
	public IEnumerable<Decal> GetDecalsMatchingSelection(Decal selectedDecal, bool dontCheckOrientation)
	{
		foreach (DecalState ds in _decalsByTopLeft.Values)
		{
			Decal decal = ds.Decal;
			if (decal != selectedDecal && decal.ID == selectedDecal.ID && (dontCheckOrientation || (decal.Rotation == selectedDecal.Rotation && decal.FlipX == selectedDecal.FlipX)))
			{
				yield return decal;
			}
		}
	}

	/// <summary>
	/// Returns the decals that mirror the specified decal depending on the current paint mirror settings.
	/// </summary>
	/// <param name="exactMirror">If true, only perfect decal mirrors will be returned. If false, any decal of the same rectangular size will be returned.</param>
	public IEnumerable<Decal> GetMirroredDecals(Decal decal, bool exactMirror = false)
	{
		foreach (var mirroredDecalsAxis in GetMirroredDecalsAxes(decal, exactMirror))
		{
			yield return mirroredDecalsAxis.Decal;
		}
	}

	/// <summary>
	/// Returns the decals that mirror the specified decal depending on the current paint mirror settings.
	/// </summary>
	/// <param name="exactMirror">If true, only perfect decal mirrors will be returned. If false, any decal of the same rectangular size will be returned.</param>
	public IEnumerable<(Decal Decal, MirrorAxis Mirror)> GetMirroredDecalsAxes(Decal decal, bool exactMirror = false)
	{
		if (!Ship.Metadata.PaintMirrorEnabled)
		{
			yield break;
		}
		using (TempHashSet<(Decal, MirrorAxis)> mirroredDecals = TempHashSet<(Decal, MirrorAxis)>.Alloc())
		{
			mirroredDecals.Add((decal, (MirrorAxis)0));
			if ((Ship.Metadata.PaintMirrorAxis & MirrorAxis.Vertical) != 0)
			{
				using TempList<(Decal, MirrorAxis)> toMirror = TempList<(Decal, MirrorAxis)>.Alloc(mirroredDecals);
				foreach (var item in toMirror)
				{
					Decal d = item.Item1;
					MirrorAxis axis = item.Item2;
					Decal decalX = d.MirrorX(Ship.Rules, Ship.Metadata.GetPaintCenterlineX());
					MirrorAxis newAxis = axis | MirrorAxis.Vertical;
					mirroredDecals.Add((decalX, newAxis));
					if (_TryGetDecalToYield(decalX, out var existing))
					{
						yield return (Decal: existing, Mirror: newAxis);
					}
				}
			}
			if ((Ship.Metadata.PaintMirrorAxis & MirrorAxis.Horizontal) != 0)
			{
				using TempList<(Decal, MirrorAxis)> toMirror = TempList<(Decal, MirrorAxis)>.Alloc(mirroredDecals);
				foreach (var item2 in toMirror)
				{
					Decal d2 = item2.Item1;
					MirrorAxis axis2 = item2.Item2;
					Decal decalY = d2.MirrorY(Ship.Rules, Ship.Metadata.GetPaintCenterlineY());
					MirrorAxis newAxis2 = axis2 | MirrorAxis.Horizontal;
					mirroredDecals.Add((decalY, newAxis2));
					if (_TryGetDecalToYield(decalY, out var existing2))
					{
						yield return (Decal: existing2, Mirror: newAxis2);
					}
				}
			}
			if ((Ship.Metadata.PaintMirrorAxis & MirrorAxis.DiagonalNESW) != 0)
			{
				using TempList<(Decal, MirrorAxis)> toMirror = TempList<(Decal, MirrorAxis)>.Alloc(mirroredDecals);
				foreach (var item3 in toMirror)
				{
					Decal d3 = item3.Item1;
					MirrorAxis axis3 = item3.Item2;
					Decal decalNESW = d3.MirrorNESW(Ship.Rules, Ship.Metadata.GetPaintCenterlineNESW());
					MirrorAxis newAxis3 = axis3 | MirrorAxis.DiagonalNESW;
					mirroredDecals.Add((decalNESW, newAxis3));
					if (_TryGetDecalToYield(decalNESW, out var existing3))
					{
						yield return (Decal: existing3, Mirror: newAxis3);
					}
				}
			}
			if ((Ship.Metadata.PaintMirrorAxis & MirrorAxis.DiagonalNWSE) == 0)
			{
				yield break;
			}
			using TempList<(Decal, MirrorAxis)> nwseItems = TempList<(Decal, MirrorAxis)>.Alloc(mirroredDecals);
			foreach (var item4 in nwseItems)
			{
				Decal d4 = item4.Item1;
				MirrorAxis axis4 = item4.Item2;
				Decal decalNWSE = d4.MirrorNWSE(Ship.Rules, Ship.Metadata.GetPaintCenterlineNWSE());
				MirrorAxis newAxis4 = axis4 | MirrorAxis.DiagonalNWSE;
				mirroredDecals.Add((decalNWSE, newAxis4));
				if (_TryGetDecalToYield(decalNWSE, out var existing4))
				{
					yield return (Decal: existing4, Mirror: newAxis4);
				}
			}
		}
		bool _TryGetDecalToYield(Decal mirror, out Decal reference)
		{
			if (exactMirror)
			{
				if (HasExactDecal(mirror))
				{
					reference = mirror;
					return true;
				}
			}
			else
			{
				Decal? existing5 = this[mirror.Location];
				if (existing5.HasValue && existing5.Value.ID == mirror.ID && existing5.Value.GetRect(Ship.Rules) == mirror.GetRect(Ship.Rules))
				{
					reference = existing5.Value;
					return true;
				}
			}
			reference = default;
			return false;
		}
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	private void OnPartAdded(Part part)
	{
		IntRect r = part.Rect.Inflate(1, 1);
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				if (_decalsByCell.TryGetValue(new IntVector2(x, y), out DecalState ds) && ds.Primitive == null)
				{
					CreatePrimitive(ds);
				}
			}
		}
	}

	/// <summary>
	/// Called when a part is removed from the ship.
	/// </summary>
	private void OnPartRemoved(Part part)
	{
		using TempHashSet<DecalState> decals = TempHashSet<DecalState>.Alloc();
		IntRect r = part.Rect.Inflate(1, 1);
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				if (_decalsByCell.TryGetValue(new IntVector2(x, y), out DecalState ds) && ds.Primitive != null)
				{
					decals.Add(ds);
				}
			}
		}
		foreach (DecalState ds2 in decals)
		{
			IntRect decalRect = new IntRect(in ds2.Decal.Location, Rules.RoofDecals[ds2.Decal.ID].GetSize(ds2.Decal.Rot0Size, ds2.Decal.Rotation));
			if (!Ship.Parts.HasPartAt(decalRect.Inflate(1, 1)))
			{
				ds2.Primitive.Dispose();
				ds2.Primitive = null;
			}
		}
	}

	/// <summary>
	/// Creates the primitive for the specified DecalState.
	/// </summary>
	private void CreatePrimitive(DecalState ds)
	{
		RoofDecalInfo info = Rules.RoofDecals[ds.Decal.ID];
		Quad quad = new Quad(new IntRect(in ds.Decal.Location, info.GetSize(ds.Decal.Rot0Size, ds.Decal.Rotation)), info.UVRect);
		ds.Decal.ModifyQuad(ref quad);
		ds.Primitive = _decalQuads[info.SubLayerIndex].CreatePrimitive(quad);
	}
}
