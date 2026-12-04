using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling.Collections;
using Halfling.Geometry.Containers;
using Halfling.Pooling;

namespace Halfling.Geometry.Containers2D;

/// <summary>
/// Stores geometric objects using a binary tree that makes searching for such objects run in approximately logarithmic time.
/// </summary>
/// <remarks>
/// The implementation of this class is largely based on the b2DynamicTree in Box2D.
/// </remarks>
public class GeoTree<TObj, TPos> : CollectionBase<Geo<TObj, TPos>> where TPos : IShapeMethods<Rect>, IBounded2D
{
	/// <summary>
	/// A single node in the GeoTree.
	/// </summary>
	private class Node
	{
		public Node? Child1;

		public Node? Child2;

		public Node? Parent;

		public Geo<TObj, TPos> Geo;

		public int Key;

		public Rect Bounds;

		public uint LayerMask;

		public int Height;

		public int Count;

		/// <summary>
		/// Gets whether this node is a leaf node.
		/// </summary>
		[MemberNotNullWhen(false, new string[] { "Child1", "Child2" })]
		public bool IsLeaf
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			[MemberNotNullWhen(false, new string[] { "Child1", "Child2" })]
			get
			{
				return Height == 0;
			}
		}

		/// <summary>
		/// Should be called before this node is recycled.
		/// </summary>
		public void Clear()
		{
			Child1 = null;
			Child2 = null;
			Parent = null;
			Geo = default;
		}

		/// <summary>
		/// Sets this Node to be a leaf node containing the specified geo.
		/// </summary>
		public void Set(Geo<TObj, TPos> geo, int key, GeoTree<TObj, TPos> tree)
		{
			Geo = geo;
			Key = key;
			Bounds = tree.GetLeafBounds(geo.Position);
			LayerMask = (uint)(1 << geo.Layer);
			Height = 0;
			Count = 1;
		}

		/// <summary>
		/// Sets this Node to be an internal node with the specified children.
		/// Sets the children's parents to be this node.
		/// </summary>
		public void Set(Node child1, Node child2)
		{
			Child1 = child1;
			Child2 = child2;
			Bounds = Rect.BoundRects(in child1.Bounds, in child2.Bounds);
			LayerMask = child1.LayerMask | child2.LayerMask;
			Height = Mathx.Max(child1.Height, child2.Height) + 1;
			Count = child1.Count + child2.Count;
			child1.Parent = this;
			child2.Parent = this;
		}

		/// <summary>
		/// Returns whether this node matches the specified bitwise layer mask.
		/// </summary>
		public bool MatchesLayerMask(uint layerMask)
		{
			return (LayerMask & layerMask) != 0;
		}

		/// <summary>
		/// Returns all the Geos in this node or its descendants.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> GetAllGeos(uint layerMask, Predicate<Geo<TObj, TPos>>? condition)
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> allGeo in Child1.GetAllGeos(layerMask, condition))
			{
				yield return allGeo;
			}
			foreach (Geo<TObj, TPos> allGeo2 in Child2.GetAllGeos(layerMask, condition))
			{
				yield return allGeo2;
			}
		}

		/// <summary>
		/// Returns all the objects in this node or its descendants.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<TObj> GetAllObjects(uint layerMask, Predicate<Geo<TObj, TPos>>? condition)
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo.Object;
				}
				yield break;
			}
			foreach (TObj allObject in Child1.GetAllObjects(layerMask, condition))
			{
				yield return allObject;
			}
			foreach (TObj allObject2 in Child2.GetAllObjects(layerMask, condition))
			{
				yield return allObject2;
			}
		}

		/// <summary>
		/// Returns all the positions in this node or its descendants.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<TPos> GetAllPositions(uint layerMask, Predicate<Geo<TObj, TPos>>? condition)
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo.Position;
				}
				yield break;
			}
			foreach (TPos allPosition in Child1.GetAllPositions(layerMask, condition))
			{
				yield return allPosition;
			}
			foreach (TPos allPosition2 in Child2.GetAllPositions(layerMask, condition))
			{
				yield return allPosition2;
			}
		}

		/// <summary>
		/// Returns all of the leaf keys in this node or its descendants.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> GetAllKeys(uint layerMask, Predicate<Geo<TObj, TPos>>? condition)
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int allKey in Child1.GetAllKeys(layerMask, condition))
			{
				yield return allKey;
			}
			foreach (int allKey2 in Child2.GetAllKeys(layerMask, condition))
			{
				yield return allKey2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions match exactly the specified position.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindAt<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (!search.ContainedBy(in bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (search.Equals(Geo.Position) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindAt(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindAt(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions match exactly the specified position.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysAt<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (!search.ContainedBy(in bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (search.Equals(Geo.Position) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysAt(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysAt(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions are contained entirely within the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindWithin<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (Geo<TObj, TPos> allGeo in GetAllGeos(layerMask, condition))
				{
					yield return allGeo;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.Contains(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindWithin(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindWithin(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions are contained entirely within the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysWithin<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (int allKey in GetAllKeys(layerMask, condition))
				{
					yield return allKey;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.Contains(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysWithin(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysWithin(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions entirely contain the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindContains<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (!search.ContainedBy(in bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.ContainedBy(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindContains(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindContains(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions entirely contain the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysContains<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (!search.ContainedBy(in bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.ContainedBy(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysContains(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysContains(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions intersect with the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindIntersectsWith<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (Geo<TObj, TPos> allGeo in GetAllGeos(layerMask, condition))
				{
					yield return allGeo;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.IntersectsWith(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindIntersectsWith(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindIntersectsWith(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions intersect with the specified area.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysIntersectsWith<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (int allKey in GetAllKeys(layerMask, condition))
				{
					yield return allKey;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = Geo.Position;
				if (reference.IntersectsWith(in s) && (condition?.Invoke(Geo) ?? true))
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysIntersectsWith(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysIntersectsWith(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions match approximately the specified position.
		/// This is much faster than the regular FindAt() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindAtApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask) || !search.ContainedBy(in Bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindAtApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindAtApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions match approximately the specified position.
		/// This is much faster than the regular FindAt() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysAtApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask) || !search.ContainedBy(in Bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysAtApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysAtApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions are contained approximately within the specified area.
		/// This is much faster than the regular FindWithin() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindWithinApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (Geo<TObj, TPos> allGeo in GetAllGeos(layerMask, condition))
				{
					yield return allGeo;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2) || IsLeaf)
			{
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindWithinApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindWithinApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions are contained approximately within the specified area.
		/// This is much faster than the regular FindWithin() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysWithinApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (int allKey in GetAllKeys(layerMask, condition))
				{
					yield return allKey;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2) || IsLeaf)
			{
				yield break;
			}
			foreach (int item in Child1.FindKeysWithinApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysWithinApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions approximately contain the specified area.
		/// This is much faster than the regular FindContains() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindContainsApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask) || !search.ContainedBy(in Bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindContainsApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindContainsApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions approximately contain the specified area.
		/// This is much faster than the regular FindContains() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysContainsApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask) || !search.ContainedBy(in Bounds))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysContainsApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysContainsApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the Geos whose positions approximately intersect with the specified area.
		/// This is much faster than the regular FindIntersectsWith() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<Geo<TObj, TPos>> FindIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (Geo<TObj, TPos> allGeo in GetAllGeos(layerMask, condition))
				{
					yield return allGeo;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Geo;
				}
				yield break;
			}
			foreach (Geo<TObj, TPos> item in Child1.FindIntersectsWithApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (Geo<TObj, TPos> item2 in Child2.FindIntersectsWithApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}

		/// <summary>
		/// Returns all of the keys whose positions approximately intersect with the specified area.
		/// This is much faster than the regular FindIntersectsWith() method.
		/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
		/// to short-circuit the search process to save CPU time.
		/// </summary>
		/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
		public IEnumerable<int> FindKeysIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask, Predicate<Geo<TObj, TPos>>? condition) where TSearch : IShapeMethods<Rect>
		{
			if (!MatchesLayerMask(layerMask))
			{
				yield break;
			}
			ref Rect bounds = ref Bounds;
			if (search.Contains(in bounds))
			{
				foreach (int allKey in GetAllKeys(layerMask, condition))
				{
					yield return allKey;
				}
				yield break;
			}
			ref Rect bounds2 = ref Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				yield break;
			}
			if (IsLeaf)
			{
				if (condition?.Invoke(Geo) ?? true)
				{
					yield return Key;
				}
				yield break;
			}
			foreach (int item in Child1.FindKeysIntersectsWithApproximate(search, layerMask, condition))
			{
				yield return item;
			}
			foreach (int item2 in Child2.FindKeysIntersectsWithApproximate(search, layerMask, condition))
			{
				yield return item2;
			}
		}
	}

	private const int INIT_NODES = 32;

	private static readonly IComparer<(Node Node, float SqrDist)> s_closestComparer = Comparer<(Node, float)>.Create(((Node Node, float SqrDist) a, (Node Node, float SqrDist) b) => a.SqrDist.CompareTo(b.SqrDist));

	private Node? _root;

	private readonly Dictionary<int, Node> _leaves = new Dictionary<int, Node>();

	private int _nextKey = int.MinValue;

	private readonly Stack<Node> _recycledNodes = new Stack<Node>();

	/// <summary>
	/// Gets the number of Geos in this GeoTree.
	/// </summary>
	public override int Count => _leaves.Count;

	/// <summary>
	/// Restricts enumeration to only the objects in this GeoTree and not their associated positions.
	/// </summary>
	public IEnumerable<TObj> Objects => this.Select((Geo<TObj, TPos> geo) => geo.Object);

	/// <summary>
	/// Restricts enumeration to only the positions in this GeoTree and not their associated objects.
	/// </summary>
	public IEnumerable<TPos> Positions => this.Select((Geo<TObj, TPos> geo) => geo.Position);

	/// <summary>
	/// Returns all the keys that correspond to objects currently in this GeoTree.
	/// </summary>
	public IEnumerable<int> Keys => _leaves.Keys;

	/// <summary>
	/// Gets the Geo that matches the corresponding key.
	/// </summary>
	public Geo<TObj, TPos> this[int key] => _leaves[key].Geo;

	/// <summary>
	/// Gets or sets the amount by which a stored object's bounds should be inflated so that small movements don't force the tree to be recalculated.
	/// This is in absolute units not dependent on the size of the object.
	/// </summary>
	public float BoundsInflate { get; set; }

	/// <summary>
	/// Gets or sets the amount by which a stored object's bounds should be inflated so that small movements don't force the tree to be recalculated.
	/// This is in units relative to the size of the object's original bounds.
	/// </summary>
	public float BoundsInflateFactor { get; set; } = 0.5f;

	/// <summary>
	/// Creates a new, empty GeoTree.
	/// </summary>
	public GeoTree()
	{
		AddRecycledNodes(32);
	}

	/// <summary>
	/// Creates a new GeoTree filled with Geos from the specified collection.
	/// </summary>
	public GeoTree(IEnumerable<Geo<TObj, TPos>> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		AddRecycledNodes(32);
		AddRange(collection);
	}

	/// <summary>
	/// Adds a Geo to this GeoTree.
	/// </summary>
	public override void Add(Geo<TObj, TPos> geo)
	{
		AddGetKey(geo);
	}

	/// <summary>
	/// Adds a Geo to this GeoTree.
	/// </summary>
	/// <param name="obj">The object associated with the position.</param>
	/// <param name="pos">The position associated with the object.</param>
	/// <param name="layer">The layer on which the object exists. Must be between 0 and 31, inclusive.</param>
	public void Add(TObj obj, TPos pos, int layer = 0)
	{
		AddGetKey(new Geo<TObj, TPos>(obj, pos, layer));
	}

	/// <summary>
	/// Adds a Geo to this GeoTree.
	/// </summary>
	/// <returns>A key that can be used to efficiently access or modify the added object.</returns>
	public int AddGetKey(Geo<TObj, TPos> geo)
	{
		Node leaf = AllocateNode(geo, out var key);
		AddLeaf(leaf);
		return key;
	}

	/// <summary>
	/// Adds a Geo to this GeoTree.
	/// </summary>
	/// <param name="obj">The object associated with the position.</param>
	/// <param name="pos">The position associated with the object.</param>
	/// <param name="layer">The layer on which the object exists. Must be between 0 and 31, inclusive.</param>
	/// <returns>A key that can be used to efficiently access or modify the added object.</returns>
	public int AddGetKey(TObj obj, TPos pos, int layer = 0)
	{
		return AddGetKey(new Geo<TObj, TPos>(obj, pos, layer));
	}

	/// <summary>
	/// Moves the Geo that corresponds to the specified key to the specified new position.
	/// </summary>
	/// <param name="newLayer">If not null, moves the object to this layer.</param>
	/// <returns>Whether the specified Geo was found and moved.</returns>
	public bool Move(int key, TPos newPos, int? newLayer = null)
	{
		if (_leaves.TryGetValue(key, out Node leaf))
		{
			MoveLeaf(leaf, newPos, newLayer);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Moves the first occurrence of the specified Geo to the specified new position.
	/// </summary>
	/// <param name="newLayer">If not null, moves the object to this layer.</param>
	/// <returns>Whether the specified Geo was found and moved.</returns>
	public bool Move(Geo<TObj, TPos> geo, TPos newPos, int? newLayer = null)
	{
		Node leaf = GetLeaf(geo);
		if (leaf != null)
		{
			MoveLeaf(leaf, newPos, newLayer);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Moves the first occurrence the specified Geo to the specified new position.
	/// </summary>
	/// <param name="newLayer">If not null, moves the object to this layer.</param>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified Geo was found and moved.</returns>
	public bool Move(TObj obj, TPos curPos, TPos newPos, int? newLayer = null, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, curPos, layerMask);
		if (leaf != null)
		{
			MoveLeaf(leaf, newPos, newLayer);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Moves the first occurrence of the specified object to the specified new position.
	/// </summary>
	/// <param name="newLayer">If not null, moves the object to this layer.</param>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified object was found and moved.</returns>
	public bool Move(TObj obj, TPos newPos, int? newLayer = null, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, layerMask);
		if (leaf != null)
		{
			MoveLeaf(leaf, newPos, newLayer);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Moves the first occurrence of the specified position to the specified new position.
	/// </summary>
	/// <param name="newLayer">If not null, moves the object to this layer.</param>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified position was found and moved.</returns>
	public bool Move(TPos curPos, TPos newPos, int? newLayer = null, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(curPos, layerMask);
		if (leaf != null)
		{
			MoveLeaf(leaf, newPos, newLayer);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the Geo that corresponds to the specified key from this GeoTree.
	/// </summary>
	/// <returns>Whether the specified key was found and removed.</returns>
	public bool Remove(int key)
	{
		if (_leaves.TryGetValue(key, out Node leaf))
		{
			RemoveLeaf(leaf);
			RecycleNode(leaf);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of the specified Geo from this GeoTree.
	/// </summary>
	/// <returns>Whether the specified Geo was found and removed.</returns>
	public override bool Remove(Geo<TObj, TPos> geo)
	{
		Node leaf = GetLeaf(geo);
		if (leaf != null)
		{
			RemoveLeaf(leaf);
			RecycleNode(leaf);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of the specified Geo from this GeoTree.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified Geo was found and removed.</returns>
	public bool Remove(TObj obj, TPos pos, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, pos, layerMask);
		if (leaf != null)
		{
			RemoveLeaf(leaf);
			RecycleNode(leaf);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of the specified object and its associated position from this GeoTree.
	/// That this is a linear-time operation.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified object was found and removed.</returns>
	public bool RemoveObject(TObj obj, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, layerMask);
		if (leaf != null)
		{
			RemoveLeaf(leaf);
			RecycleNode(leaf);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of the specified position and its associated object from this GeoTree.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <returns>Whether the specified position was found and removed.</returns>
	public bool RemovePosition(TPos pos, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(pos, layerMask);
		if (leaf != null)
		{
			RemoveLeaf(leaf);
			RecycleNode(leaf);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all Geos from this GeoTree.
	/// </summary>
	public override void Clear()
	{
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.IsLeaf)
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
			RecycleNode(n);
		}
		_root = null;
		_leaves.Clear();
	}

	/// <summary>
	/// Returns whether the specified key corresponds to a Geo currently in this GeoTree.
	/// </summary>
	public bool Contains(int key)
	{
		return _leaves.ContainsKey(key);
	}

	/// <summary>
	/// Returns whether this GeoTree contains the specified Geo.
	/// </summary>
	public override bool Contains(Geo<TObj, TPos> geo)
	{
		return GetLeaf(geo) != null;
	}

	/// <summary>
	/// Returns whether this GeoTree contains the specified Geo.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool Contains(TObj obj, TPos pos, uint layerMask = uint.MaxValue)
	{
		return GetLeaf(obj, pos, layerMask) != null;
	}

	/// <summary>
	/// Returns whether this GeoTree contains the specified object regardless of its associated position.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool ContainsObject(TObj obj, uint layerMask = uint.MaxValue)
	{
		return GetLeaf(obj, layerMask) != null;
	}

	/// <summary>
	/// Returns whether this GeoTree contains the specified position regardless of its associated object.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool ContainsPosition(TPos pos, uint layerMask = uint.MaxValue)
	{
		return GetLeaf(pos, layerMask) != null;
	}

	/// <summary>
	/// Attempts to retrieve the Geo that corresponds to the specified key.
	/// </summary>
	public bool TryGet(int key, out Geo<TObj, TPos> geo)
	{
		if (_leaves.TryGetValue(key, out Node leaf))
		{
			geo = leaf.Geo;
			return true;
		}
		geo = default;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the object that corresponds to the specified key.
	/// </summary>
	public bool TryGet(int key, [MaybeNullWhen(false)] out TObj obj)
	{
		if (_leaves.TryGetValue(key, out Node leaf))
		{
			obj = leaf.Geo.Object;
			return true;
		}
		obj = default;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the position that corresponds to the specified key.
	/// </summary>
	public bool TryGet(int key, [MaybeNullWhen(false)] out TPos pos)
	{
		if (_leaves.TryGetValue(key, out Node leaf))
		{
			pos = leaf.Geo.Position;
			return true;
		}
		pos = default;
		return false;
	}

	/// <summary>
	/// Returns the key that matches the first occurrence of the specified Geo.
	/// </summary>
	public int GetKey(Geo<TObj, TPos> geo)
	{
		Node leaf = GetLeaf(geo);
		if (leaf != null)
		{
			return leaf.Key;
		}
		throw new InvalidOperationException("The specified Geo was not found in the GeoTree.");
	}

	/// <summary>
	/// Returns the key that matches the first occurrence of the specified Geo.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public int GetKey(TObj obj, TPos pos, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, pos, layerMask);
		if (leaf != null)
		{
			return leaf.Key;
		}
		throw new InvalidOperationException("The specified Geo was not found in the GeoTree.");
	}

	/// <summary>
	/// Returns the key that matches the first occurrence of the specified object.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public int GetKey(TObj obj, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, layerMask);
		if (leaf != null)
		{
			return leaf.Key;
		}
		throw new InvalidOperationException("The specified Geo was not found in the GeoTree.");
	}

	/// <summary>
	/// Returns the key that matches the first occurrence of the specified position.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public int GetKey(TPos pos, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(pos, layerMask);
		if (leaf != null)
		{
			return leaf.Key;
		}
		throw new InvalidOperationException("The specified Geo was not found in the GeoTree.");
	}

	/// <summary>
	/// Attempts to retrieve the key that matches the first occurrence of the specified Geo.
	/// </summary>
	public bool TryGetKey(Geo<TObj, TPos> geo, out int key)
	{
		Node leaf = GetLeaf(geo);
		if (leaf != null)
		{
			key = leaf.Key;
			return true;
		}
		key = 0;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the key that matches the first occurrence of the specified Geo.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool TryGetKey(TObj obj, TPos pos, out int key, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, pos, layerMask);
		if (leaf != null)
		{
			key = leaf.Key;
			return true;
		}
		key = 0;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the key that matches the first occurrence of the specified object.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool TryGetKey(TObj obj, out int key, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(obj, layerMask);
		if (leaf != null)
		{
			key = leaf.Key;
			return true;
		}
		key = 0;
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the key that matches the first occurrence of the specified position.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool TryGetKey(TPos pos, out int key, uint layerMask = uint.MaxValue)
	{
		Node leaf = GetLeaf(pos, layerMask);
		if (leaf != null)
		{
			key = leaf.Key;
			return true;
		}
		key = 0;
		return false;
	}

	/// <summary>
	/// Returns an enumerator that iterates through the Geos in this GeoTree.
	/// </summary>
	public override IEnumerator<Geo<TObj, TPos>> GetEnumerator()
	{
		return _leaves.Values.Select((Node leaf) => leaf.Geo).GetEnumerator();
	}

	/// <summary>
	/// Returns the Geos in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	public IEnumerable<Geo<TObj, TPos>> GetGeos(uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (_root != null)
		{
			return _root.GetAllGeos(layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with the Geos in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	public void GetGeos(ICollection<Geo<TObj, TPos>> geos, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (geos == null)
		{
			throw new ArgumentNullException("geos");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					geos.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the objects in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<TObj> GetObjects(uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (_root != null)
		{
			return _root.GetAllObjects(layerMask, condition);
		}
		return Enumerable.Empty<TObj>();
	}

	/// <summary>
	/// Fills the specified collection with the objects in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void GetObjects(ICollection<TObj> objects, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (objects == null)
		{
			throw new ArgumentNullException("objects");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					objects.Add(n.Geo.Object);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the positions in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<TPos> GetPositions(uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (_root != null)
		{
			return _root.GetAllPositions(layerMask, condition);
		}
		return Enumerable.Empty<TPos>();
	}

	/// <summary>
	/// Fills the specified collection with the positions in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void GetPositions(ICollection<TPos> positions, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (positions == null)
		{
			throw new ArgumentNullException("positions");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					positions.Add(n.Geo.Position);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the keys in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> GetKeys(uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (_root != null)
		{
			return _root.GetAllKeys(layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with the keys in this GeoTree whose layers match the specified bitwise layer mask.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void GetKeys(ICollection<int> keys, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null)
	{
		if (keys == null)
		{
			throw new ArgumentNullException("keys");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					keys.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions match exactly the specified position.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindAt<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (_root != null)
		{
			return _root.FindAt(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions match exactly the specified position.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindAt<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (search.Equals(n.Geo.Position) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions match exactly the specified position.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountAt<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (search.Equals(n.Geo.Position))
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions match exactly the specified position.
	/// This method can be much faster than calling FindAt when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasAt<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (search.Equals(n.Geo.Position) && (condition == null || condition(n.Geo)))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions match exactly the specified position.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysAt<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (_root != null)
		{
			return _root.FindKeysAt(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions match exactly the specified position.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysAt<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IEquatable<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (search.Equals(n.Geo.Position) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions are contained entirely within the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindWithin<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindWithin(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions are contained entirely within the specified area.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindWithin<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Geo);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.Contains(in s) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number the Geos whose positions are contained entirely within the specified area.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountWithin<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				if (getCount == null)
				{
					count += n.Count;
					continue;
				}
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (n.MatchesLayerMask(layerMask))
					{
						if (n.IsLeaf)
						{
							count += getCount(n.Geo);
							continue;
						}
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.Contains(in s))
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions are contained entirely within the specified area.
	/// This method can be much faster than calling FindWithin when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasWithin<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							return true;
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.Contains(in s) && (condition == null || condition(n.Geo)))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions are contained entirely within the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysWithin<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindKeysWithin(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions are contained entirely within the specified area.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysWithin<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Key);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.Contains(in s) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions entirely contain the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindContains<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindContains(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions entirely contain the specified area.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindContains<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.ContainedBy(in s) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions entirely contain the specified area.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountContains<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.ContainedBy(in s))
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions entirely contain the specified area.
	/// This method can be much faster than calling FindContains when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasContains<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.ContainedBy(in s) && (condition == null || condition(n.Geo)))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions entirely contain the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysContains<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindKeysContains(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions entirely contain the specified area.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysContains<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (!search.ContainedBy(in bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.ContainedBy(in s) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions intersect with the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindIntersectsWith<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindIntersectsWith(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions intersect with the specified area.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindIntersectsWith<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Geo);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.IntersectsWith(in s) && (condition == null || condition(n.Geo)))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions intersect with the specified area.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountIntersectsWith<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				if (getCount == null)
				{
					count += n.Count;
					continue;
				}
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (n.MatchesLayerMask(layerMask))
					{
						if (n.IsLeaf)
						{
							count += getCount(n.Geo);
							continue;
						}
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.IntersectsWith(in s))
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions intersect with the specified area.
	/// This method can be much faster than calling FindIntersectsWith when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasIntersectsWith<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							return true;
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.IntersectsWith(in s) && (condition == null || condition(n.Geo)))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions intersect with the specified area.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysIntersectsWith<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root != null)
		{
			return _root.FindKeysIntersectsWith(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions intersect with the specified area.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysIntersectsWith<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Key);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				scoped ref TSearch reference = ref search;
				TSearch val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				TPos s = n.Geo.Position;
				if (reference.IntersectsWith(in s))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions match approximately the specified position.
	/// This is much faster than the regular FindAt() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindAtApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindAtApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions match approximately the specified position.
	/// This is much faster than the regular FindAt() method.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindAtApproximate<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions match approximately the specified position.
	/// This is much faster than the regular CountAt() method.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountAtApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (n.MatchesLayerMask(layerMask) && search.ContainedBy(in n.Bounds))
			{
				if (n.IsLeaf)
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
					continue;
				}
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions match approximately the specified position.
	/// This is much faster than calling the regular HasAt() method.
	/// This method can be much faster than calling FindAtApproximate when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasAtApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions match approximately the specified position.
	/// This is much faster than the regular FindAt() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysAtApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindKeysAtApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions match approximately the specified position.
	/// This is much faster than the regular FindAt() method.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysAtApproximate<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions are contained approximately within the specified area.
	/// This is much faster than the regular FindWithin() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindWithinApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindWithinApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions are contained approximately within the specified area.
	/// This is much faster than the regular FindWithin() method.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindWithinApproximate<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Geo);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
			}
			else
			{
				ref Rect bounds2 = ref n.Bounds;
				if (search.IntersectsWith(in bounds2) && !n.IsLeaf)
				{
					stack.Push(n.Child1);
					stack.Push(n.Child2);
				}
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions are contained approximately within the specified area.
	/// This is much faster than the regular CountWithin() method.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountWithinApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				if (getCount == null)
				{
					count += n.Count;
					continue;
				}
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (n.MatchesLayerMask(layerMask))
					{
						if (n.IsLeaf)
						{
							count += getCount(n.Geo);
							continue;
						}
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
			}
			else
			{
				ref Rect bounds2 = ref n.Bounds;
				if (search.IntersectsWith(in bounds2) && !n.IsLeaf)
				{
					stack.Push(n.Child1);
					stack.Push(n.Child2);
				}
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions are contained approximately within the specified area.
	/// This is much faster than calling the regular HasWithin() method.
	/// This method can be much faster than calling FindWithinApproximate when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasWithinApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							return true;
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
			}
			else
			{
				ref Rect bounds2 = ref n.Bounds;
				if (search.IntersectsWith(in bounds2) && !n.IsLeaf)
				{
					stack.Push(n.Child1);
					stack.Push(n.Child2);
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions are contained approximately within the specified area.
	/// This is much faster than the regular FindWithin() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysWithinApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindKeysWithinApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions are contained approximately within the specified area.
	/// This is much faster than the regular FindWithin() method.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysWithinApproximate<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Key);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
			}
			else
			{
				ref Rect bounds2 = ref n.Bounds;
				if (search.IntersectsWith(in bounds2) && !n.IsLeaf)
				{
					stack.Push(n.Child1);
					stack.Push(n.Child2);
				}
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions approximately contain the specified area.
	/// This is much faster than the regular FindContains() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindContainsApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindContainsApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions approximately contain the specified area.
	/// This is much faster than the regular FindContains() method.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindContainsApproximate<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions approximately contain the specified area.
	/// This is much faster than the regular CountContains() method.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountContainsApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (n.MatchesLayerMask(layerMask) && search.ContainedBy(in n.Bounds))
			{
				if (n.IsLeaf)
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
					continue;
				}
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions approximately contain the specified area.
	/// This is much faster than the regular HasContains() method.
	/// This method can be much faster than calling FindContainsApproximate when you only need to know whether such Geos exist.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public bool HasContainsApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions approximately contain the specified area.
	/// This is much faster than the regular FindContains() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysContainsApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindKeysContainsApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions approximately contain the specified area.
	/// This is much faster than the regular FindContains() method.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysContainsApproximate<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !search.ContainedBy(in n.Bounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns all of the Geos whose positions approximately intersect with the specified area.
	/// This is much faster than the regular FindIntersectsWith() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<Geo<TObj, TPos>> FindIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindIntersectsWithApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<Geo<TObj, TPos>>();
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos whose positions approximately intersect with the specified area.
	/// This is much faster than the regular FindIntersectsWith() method.
	/// When all matching Geos are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindIntersectsWithApproximate<TSearch>(TSearch search, ICollection<Geo<TObj, TPos>> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Geo);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Geo);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the number of Geos whose positions approximately intersect with the specified area.
	/// This is much faster than the regular CountIntersectsWith() method.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	/// <param name="getCount">If not null, should return how many the passed Geo should be counted as. If null, each Geo will be counted as one.</param>
	public int CountIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Func<Geo<TObj, TPos>, int>? getCount = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return 0;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		int count = 0;
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				if (getCount == null)
				{
					count += n.Count;
					continue;
				}
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (n.MatchesLayerMask(layerMask))
					{
						if (n.IsLeaf)
						{
							count += getCount(n.Geo);
							continue;
						}
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (search.IntersectsWith(in bounds2))
			{
				if (n.IsLeaf)
				{
					count += getCount?.Invoke(n.Geo) ?? 1;
					continue;
				}
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return count;
	}

	/// <summary>
	/// Returns whether there are any Geos whose positions approximately intersect with the specified area.
	/// This is much faster than the regular HasIntersectsWith() method.
	/// This method can be much faster than calling FindIntersectsWithApproximate when you only need to know whether such Geos exist.
	/// </summary>
	public bool HasIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root == null)
		{
			return false;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							return true;
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					return true;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the keys whose positions approximately intersect with the specified area.
	/// This is much faster than the regular FindIntersectsWith() method.
	/// The tree is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<int> FindKeysIntersectsWithApproximate<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (_root != null)
		{
			return _root.FindKeysIntersectsWithApproximate(search, layerMask, condition);
		}
		return Enumerable.Empty<int>();
	}

	/// <summary>
	/// Fills the specified collection with all of the keys whose positions approximately intersect with the specified area.
	/// This is much faster than the regular FindIntersectsWith() method.
	/// When all matching keys are desired, this overload is significantly faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindKeysIntersectsWithApproximate<TSearch>(TSearch search, ICollection<int> found, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null)
		{
			return;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			ref Rect bounds = ref n.Bounds;
			if (search.Contains(in bounds))
			{
				int startCount = stack.Count;
				stack.Push(n);
				while (stack.Count > startCount)
				{
					n = stack.Pop();
					if (!n.MatchesLayerMask(layerMask))
					{
						continue;
					}
					if (n.IsLeaf)
					{
						if (condition == null || condition(n.Geo))
						{
							found.Add(n.Key);
						}
					}
					else
					{
						stack.Push(n.Child1);
						stack.Push(n.Child2);
					}
				}
				continue;
			}
			ref Rect bounds2 = ref n.Bounds;
			if (!search.IntersectsWith(in bounds2))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (condition == null || condition(n.Geo))
				{
					found.Add(n.Key);
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
	}

	/// <summary>
	/// Returns the single Geo that is closest to the specified shape, or null if there are no Geos.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public (Geo<TObj, TPos> Geo, float Distance)? FindSingleClosest<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null || !_root.MatchesLayerMask(layerMask))
		{
			return null;
		}
		using TempMinQueue<(Node, float)> queue = TempMinQueue<(Node, float)>.Alloc(s_closestComparer);
		queue.Enqueue((_root, GetSqrDist(_root, search)));
		while (queue.Count > 0)
		{
			var (node, sqrDist) = queue.Dequeue();
			if (node.IsLeaf)
			{
				if (condition == null || condition(node.Geo))
				{
					return (node.Geo, Mathx.Sqrt(sqrDist));
				}
				continue;
			}
			if (node.Child1.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child1, GetSqrDist(node.Child1, search)));
			}
			if (node.Child2.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child2, GetSqrDist(node.Child2, search)));
			}
		}
		return null;
	}

	/// <summary>
	/// Returns all of the Geos in order of closest to the specified shape.
	/// The container is traversed as the returned enumerable is iterated, meaning that it is possible
	/// to short-circuit the search process to save CPU time.
	/// </summary>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public IEnumerable<(Geo<TObj, TPos> Geo, float Distance)> FindClosest<TSearch>(TSearch search, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (_root == null || !_root.MatchesLayerMask(layerMask))
		{
			yield break;
		}
		using TempMinQueue<(Node Node, float SqrDist)> queue = TempMinQueue<(Node, float)>.Alloc(s_closestComparer);
		queue.Enqueue((_root, GetSqrDist(_root, search)));
		while (queue.Count > 0)
		{
			var (node, sqrDist) = queue.Dequeue();
			if (node.IsLeaf)
			{
				if (condition?.Invoke(node.Geo) ?? true)
				{
					yield return (Geo: node.Geo, Distance: Mathx.Sqrt(sqrDist));
				}
				continue;
			}
			if (node.Child1.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child1, GetSqrDist(node.Child1, search)));
			}
			if (node.Child2.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child2, GetSqrDist(node.Child2, search)));
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the Geos in order of closest to the specified shape.
	/// When there if no reason to short-circuit the search, this method is much faster than the overload that returns an IEnumerable.
	/// </summary>
	/// <param name="maxToFind">The maximum number of Geos to add to the collection. If significantly less than the size of the collection, can greatly improve search speed.</param>
	/// <param name="layerMask">The bitwise mask indicating the layers on which to search.</param>
	public void FindClosest<TSearch>(TSearch search, ICollection<(Geo<TObj, TPos> Geo, float Distance)> found, int maxToFind = int.MaxValue, uint layerMask = uint.MaxValue, Predicate<Geo<TObj, TPos>>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (_root == null || !_root.MatchesLayerMask(layerMask))
		{
			return;
		}
		using TempMinQueue<(Node, float)> queue = TempMinQueue<(Node, float)>.Alloc(s_closestComparer);
		queue.Enqueue((_root, GetSqrDist(_root, search)));
		while (queue.Count > 0 && maxToFind > 0)
		{
			var (node, sqrDist) = queue.Dequeue();
			if (node.IsLeaf)
			{
				if (condition == null || condition(node.Geo))
				{
					found.Add((node.Geo, Mathx.Sqrt(sqrDist)));
					maxToFind--;
				}
				continue;
			}
			if (node.Child1.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child1, GetSqrDist(node.Child1, search)));
			}
			if (node.Child2.MatchesLayerMask(layerMask))
			{
				queue.Enqueue((node.Child2, GetSqrDist(node.Child2, search)));
			}
		}
	}

	/// <summary>
	/// Adds the specified leaf node to the tree.
	/// </summary>
	private void AddLeaf(Node leaf)
	{
		if (_root == null)
		{
			_root = leaf;
			return;
		}
		Rect leafBounds = leaf.Bounds;
		Node sibling = _root;
		while (!sibling.IsLeaf)
		{
			Node child1 = sibling.Child1;
			Node child2 = sibling.Child2;
			Rect siblingBounds = sibling.Bounds;
			float perimeter = siblingBounds.Perimeter;
			float combinedPerimeter = Rect.BoundRects(in siblingBounds, in leafBounds).Perimeter;
			float createParentCost = 2f * combinedPerimeter;
			float inheritanceCost = 2f * (combinedPerimeter - perimeter);
			Rect child1Bounds = child1.Bounds;
			Rect newChild1Bounds = Rect.BoundRects(in leafBounds, in child1Bounds);
			float child1Cost;
			if (child1.IsLeaf)
			{
				child1Cost = newChild1Bounds.Perimeter + inheritanceCost;
			}
			else
			{
				float oldPerimeter = child1Bounds.Perimeter;
				float newPerimeter = newChild1Bounds.Perimeter;
				child1Cost = newPerimeter - oldPerimeter + inheritanceCost;
			}
			Rect child2Bounds = child2.Bounds;
			Rect newChild2Bounds = Rect.BoundRects(in leafBounds, in child2Bounds);
			float child2Cost;
			if (child2.IsLeaf)
			{
				child2Cost = newChild2Bounds.Perimeter + inheritanceCost;
			}
			else
			{
				float oldPerimeter2 = child2Bounds.Perimeter;
				float newPerimeter2 = newChild2Bounds.Perimeter;
				child2Cost = newPerimeter2 - oldPerimeter2 + inheritanceCost;
			}
			if (createParentCost < child1Cost && createParentCost < child2Cost)
			{
				break;
			}
			sibling = ((!(child1Cost < child2Cost)) ? child2 : child1);
		}
		Node oldParent = sibling.Parent;
		Node newParent = AllocateNode(sibling, leaf);
		newParent.Parent = oldParent;
		if (oldParent != null)
		{
			if (oldParent.Child1 == sibling)
			{
				oldParent.Child1 = newParent;
			}
			else
			{
				oldParent.Child2 = newParent;
			}
		}
		else
		{
			_root = newParent;
		}
		WalkUpAndFix(leaf.Parent);
	}

	/// <summary>
	/// Moves the specified leaf node's Geo to the new position.
	/// The leaf node may be re-inserted as necessary.
	/// </summary>
	private void MoveLeaf(Node leaf, TPos newPos, int? newLayer)
	{
		leaf.Geo.Position = newPos;
		if (newLayer.HasValue)
		{
			leaf.Geo.Layer = newLayer.Value;
		}
		uint newLayerMask = (uint)((1 << newLayer) ?? ((int)leaf.LayerMask));
		if (leaf.LayerMask != newLayerMask || !newPos.ContainedBy(in leaf.Bounds))
		{
			RemoveLeaf(leaf);
			leaf.Bounds = GetLeafBounds(newPos);
			leaf.LayerMask = newLayerMask;
			AddLeaf(leaf);
		}
	}

	/// <summary>
	/// Removes the specified leaf node from the tree.
	/// </summary>
	private void RemoveLeaf(Node leaf)
	{
		if (leaf == _root)
		{
			_root = null;
			return;
		}
		Node parent = leaf.Parent;
		Node grandParent = parent.Parent;
		Node sibling = ((parent.Child1 != leaf) ? parent.Child1 : parent.Child2);
		if (grandParent != null)
		{
			if (grandParent.Child1 == parent)
			{
				grandParent.Child1 = sibling;
			}
			else
			{
				grandParent.Child2 = sibling;
			}
			sibling.Parent = grandParent;
			RecycleNode(parent);
			WalkUpAndFix(grandParent);
		}
		else
		{
			_root = sibling;
			sibling.Parent = null;
			RecycleNode(parent);
		}
	}

	/// <summary>
	/// Starting at the specified node, walks up the tree fixing heights, bounds, and layer masks.
	/// </summary>
	private void WalkUpAndFix(Node? node)
	{
		while (node != null)
		{
			node = Balance(node);
			Node child1 = node.Child1;
			Node child2 = node.Child2;
			node.Height = Mathx.Max(child1.Height, child2.Height) + 1;
			node.Count = child1.Count + child2.Count;
			node.Bounds = Rect.BoundRects(in child1.Bounds, in child2.Bounds);
			node.LayerMask = child1.LayerMask | child2.LayerMask;
			node = node.Parent;
		}
	}

	/// <summary>
	/// Performs a left or right rotation of the specified subtree if it is unbalanced.
	/// </summary>
	/// <returns>The new root of the subtree.</returns>
	private Node Balance(Node a)
	{
		if (a.IsLeaf || a.Height < 2)
		{
			return a;
		}
		Node b = a.Child1;
		Node c = a.Child2;
		int balance = c.Height - b.Height;
		if (balance > 1)
		{
			Node f = c.Child1;
			Node g = c.Child2;
			c.Child1 = a;
			c.Parent = a.Parent;
			a.Parent = c;
			if (c.Parent != null)
			{
				if (c.Parent.Child1 == a)
				{
					c.Parent.Child1 = c;
				}
				else
				{
					c.Parent.Child2 = c;
				}
			}
			else
			{
				_root = c;
			}
			if (f.Height > g.Height)
			{
				c.Child2 = f;
				a.Child2 = g;
				g.Parent = a;
				a.Bounds = Rect.BoundRects(in b.Bounds, in g.Bounds);
				c.Bounds = Rect.BoundRects(in a.Bounds, in f.Bounds);
				a.Height = 1 + Mathx.Max(b.Height, g.Height);
				c.Height = 1 + Mathx.Max(a.Height, f.Height);
				a.Count = b.Count + g.Count;
				c.Count = a.Count + f.Count;
				a.LayerMask = b.LayerMask | g.LayerMask;
				c.LayerMask = a.LayerMask | f.LayerMask;
			}
			else
			{
				c.Child2 = g;
				a.Child2 = f;
				f.Parent = a;
				a.Bounds = Rect.BoundRects(in b.Bounds, in f.Bounds);
				c.Bounds = Rect.BoundRects(in a.Bounds, in g.Bounds);
				a.Height = 1 + Mathx.Max(b.Height, f.Height);
				c.Height = 1 + Mathx.Max(a.Height, g.Height);
				a.Count = b.Count + f.Count;
				c.Count = a.Count + g.Count;
				a.LayerMask = b.LayerMask | f.LayerMask;
				c.LayerMask = a.LayerMask | g.LayerMask;
			}
			return c;
		}
		if (balance < -1)
		{
			Node d = b.Child1;
			Node e = b.Child2;
			b.Child1 = a;
			b.Parent = a.Parent;
			a.Parent = b;
			if (b.Parent != null)
			{
				if (b.Parent.Child1 == a)
				{
					b.Parent.Child1 = b;
				}
				else
				{
					b.Parent.Child2 = b;
				}
			}
			else
			{
				_root = b;
			}
			if (d.Height > e.Height)
			{
				b.Child2 = d;
				a.Child1 = e;
				e.Parent = a;
				a.Bounds = Rect.BoundRects(in c.Bounds, in e.Bounds);
				b.Bounds = Rect.BoundRects(in a.Bounds, in d.Bounds);
				a.Height = 1 + Mathx.Max(c.Height, e.Height);
				b.Height = 1 + Mathx.Max(a.Height, d.Height);
				a.Count = c.Count + e.Count;
				b.Count = a.Count + d.Count;
				a.LayerMask = c.LayerMask | e.LayerMask;
				b.LayerMask = a.LayerMask | d.LayerMask;
			}
			else
			{
				b.Child2 = e;
				a.Child1 = d;
				d.Parent = a;
				a.Bounds = Rect.BoundRects(in c.Bounds, in d.Bounds);
				b.Bounds = Rect.BoundRects(in a.Bounds, in e.Bounds);
				a.Height = 1 + Mathx.Max(c.Height, d.Height);
				b.Height = 1 + Mathx.Max(a.Height, e.Height);
				a.Count = c.Count + d.Count;
				b.Count = a.Count + e.Count;
				a.LayerMask = c.LayerMask | d.LayerMask;
				b.LayerMask = a.LayerMask | e.LayerMask;
			}
			return b;
		}
		return a;
	}

	/// <summary>
	/// Returns the leaf that contains the first occurrence of the specified Geo.
	/// </summary>
	private Node? GetLeaf(Geo<TObj, TPos> geo)
	{
		return GetLeaf(geo.Object, geo.Position, (uint)(1 << geo.Layer));
	}

	/// <summary>
	/// Returns the leaf that contains the first occurrence of the specified Geo.
	/// </summary>
	private Node? GetLeaf(TObj obj, TPos pos, uint layerMask)
	{
		if (_root == null)
		{
			return null;
		}
		Rect geoBounds = pos.BoundingRect;
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !n.Bounds.Contains(in geoBounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (EqualityComparer<TObj>.Default.Equals(n.Geo.Object, obj) && EqualityComparer<TPos>.Default.Equals(n.Geo.Position, pos))
				{
					stack.Clear();
					return n;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the leaf that contains the first occurrence of the specified object.
	/// </summary>
	private Node? GetLeaf(TObj obj, uint layerMask)
	{
		if (_root == null)
		{
			return null;
		}
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (EqualityComparer<TObj>.Default.Equals(n.Geo.Object, obj))
				{
					stack.Clear();
					return n;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the leaf that contains the first occurrence of the specified position.
	/// </summary>
	private Node? GetLeaf(TPos pos, uint layerMask)
	{
		if (_root == null)
		{
			return null;
		}
		Rect posBounds = pos.BoundingRect;
		using TempStack<Node> stack = TempStack<Node>.Alloc();
		stack.Push(_root);
		while (stack.Count > 0)
		{
			Node n = stack.Pop();
			if (!n.MatchesLayerMask(layerMask) || !n.Bounds.Contains(in posBounds))
			{
				continue;
			}
			if (n.IsLeaf)
			{
				if (n.Geo.Position.Equals(pos))
				{
					stack.Clear();
					return n;
				}
			}
			else
			{
				stack.Push(n.Child1);
				stack.Push(n.Child2);
			}
		}
		return null;
	}

	/// <summary>
	/// Allocates a new Node object either from the heap or from the collection of recycled nodes.
	/// Sets the new Node to be a leaf node containing the specified Geo.
	/// </summary>
	private Node AllocateNode(Geo<TObj, TPos> geo, out int key)
	{
		Node ret;
		if (_recycledNodes.Count > 0)
		{
			ret = _recycledNodes.Pop();
		}
		else
		{
			AddRecycledNodes(31);
			ret = new Node();
		}
		do
		{
			key = _nextKey++;
		}
		while (_leaves.ContainsKey(key));
		ret.Set(geo, key, this);
		_leaves.Add(key, ret);
		return ret;
	}

	/// <summary>
	/// Allocates a new Node object either from the heap or from the collection of recycled nodes.
	/// Sets the new Node to be an internal node containing the specified children.
	/// </summary>
	private Node AllocateNode(Node child1, Node child2)
	{
		Node ret;
		if (_recycledNodes.Count > 0)
		{
			ret = _recycledNodes.Pop();
		}
		else
		{
			AddRecycledNodes(31);
			ret = new Node();
		}
		ret.Set(child1, child2);
		return ret;
	}

	/// <summary>
	/// Recycles the specified Node object back into the _recycledNodes collection.
	/// </summary>
	private void RecycleNode(Node node)
	{
		if (node.IsLeaf)
		{
			_leaves.Remove(node.Key);
		}
		node.Clear();
		_recycledNodes.Push(node);
	}

	/// <summary>
	/// Adds the specified number of new Node objects to the _recycledNodes collection.
	/// </summary>
	private void AddRecycledNodes(int count)
	{
		for (int i = 0; i < count; i++)
		{
			_recycledNodes.Push(new Node());
		}
	}

	/// <summary>
	/// Returns the bounds of a leaf node for the specified position.
	/// </summary>
	private Rect GetLeafBounds(TPos pos)
	{
		Rect posBounds = pos.BoundingRect;
		float minDimension = Mathx.Min(posBounds.Width, posBounds.Height);
		float inflate = BoundsInflate + minDimension * BoundsInflateFactor;
		return posBounds.Inflate(inflate, inflate);
	}

	/// <summary>
	/// Returns the distance between the specified node and the specified search shape.
	/// If the node is a leaf node, the returned distance will be the distance from the actual Geo, not its bounding rect.
	/// </summary>
	private static float GetSqrDist<TSearch>(Node node, TSearch search) where TSearch : IShapeMethods<Rect>, IShapeMethods<TPos>
	{
		if (node.IsLeaf)
		{
			scoped ref TSearch reference = ref search;
			TSearch val = default;
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			TPos s = node.Geo.Position;
			return reference.DistanceSquaredTo(in s);
		}
		ref Rect bounds = ref node.Bounds;
		return search.DistanceSquaredTo(in bounds);
	}
}
