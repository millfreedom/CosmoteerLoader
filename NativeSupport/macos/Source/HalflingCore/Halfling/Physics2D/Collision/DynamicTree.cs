using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// A dynamic tree arranges data in a binary tree to accelerate
/// queries such as volume queries and ray casts. Leafs are proxies
/// with an AABB. In the tree we expand the proxy AABB by Settings.b2_fatAABBFactor
/// so that the proxy AABB is bigger than the client object. This allows the client
/// object to move by small amounts without triggering a tree update.
///
/// Nodes are pooled and relocatable, so we use node indices rather than pointers.
/// </summary>
public class DynamicTree<T>
{
	private readonly ThreadLocal<Stack<int>> _raycastStack = new ThreadLocal<Stack<int>>(() => new Stack<int>(256));

	private readonly ThreadLocal<Stack<int>> _queryStack = new ThreadLocal<Stack<int>>(() => new Stack<int>(256));

	[ThreadStatic]
	private static Stack<(int, AABB, int, AABB)>? _queryPairsStack;

	private int _freeList;

	private int _nodeCapacity;

	private int _nodeCount;

	private TreeNode<T>[] _nodes;

	private int _root;

	internal const int NullNode = -1;

	public AABB RootAABB
	{
		get
		{
			if (_root != -1)
			{
				return _nodes[_root].AABB;
			}
			return default;
		}
	}

	public Category RootCategories
	{
		get
		{
			if (_root != -1)
			{
				return _nodes[_root].Categories;
			}
			return Category.None;
		}
	}

	public Category RootCollidesWith
	{
		get
		{
			if (_root != -1)
			{
				return _nodes[_root].CollidesWith;
			}
			return Category.None;
		}
	}

	/// <summary>
	/// Compute the height of the binary tree in O(N) time. Should not be called often.
	/// </summary>
	public int Height
	{
		get
		{
			if (_root == -1)
			{
				return 0;
			}
			return _nodes[_root].Height;
		}
	}

	/// <summary>
	/// Get the ratio of the sum of the node areas to the root area.
	/// </summary>
	public float AreaRatio
	{
		get
		{
			if (_root == -1)
			{
				return 0f;
			}
			float rootArea = _nodes[_root].AABB.Perimeter;
			float totalArea = 0f;
			for (int i = 0; i < _nodeCapacity; i++)
			{
				if (_nodes[i].Height >= 0)
				{
					totalArea += _nodes[i].AABB.Perimeter;
				}
			}
			return totalArea / rootArea;
		}
	}

	/// <summary>
	/// Get the maximum balance of an node in the tree. The balance is the difference
	/// in height of the two children of a node.
	/// </summary>
	public int MaxBalance
	{
		get
		{
			int maxBalance = 0;
			for (int i = 0; i < _nodeCapacity; i++)
			{
				if (_nodes[i].Height > 1)
				{
					int child1 = _nodes[i].Child1;
					int child2 = _nodes[i].Child2;
					int balance = Mathx.Abs(_nodes[child2].Height - _nodes[child1].Height);
					maxBalance = Mathx.Max(maxBalance, balance);
				}
			}
			return maxBalance;
		}
	}

	/// <summary>
	/// Constructing the tree initializes the node pool.
	/// </summary>
	public DynamicTree()
	{
		_root = -1;
		_nodeCapacity = 16;
		_nodeCount = 0;
		_nodes = new TreeNode<T>[_nodeCapacity];
		for (int i = 0; i < _nodeCapacity - 1; i++)
		{
			_nodes[i].ParentOrNext = i + 1;
			_nodes[i].Height = -1;
		}
		_nodes[_nodeCapacity - 1].ParentOrNext = -1;
		_nodes[_nodeCapacity - 1].Height = -1;
		_freeList = 0;
	}

	/// <summary>
	/// Create a proxy in the tree as a leaf node. We return the index
	/// of the node instead of a pointer so that we can grow
	/// the node pool.
	/// /// </summary>
	/// <param name="aabb">The aabb.</param>
	/// <returns>Index of the created proxy</returns>
	public int AddProxy(ref AABB aabb, Category categories, Category collidesWith)
	{
		int proxyId = AllocateNode();
		Vector2 r = new Vector2(Settings.AABBExtension, Settings.AABBExtension);
		_nodes[proxyId].AABB.LowerBound = aabb.LowerBound - r;
		_nodes[proxyId].AABB.UpperBound = aabb.UpperBound + r;
		_nodes[proxyId].Categories = categories;
		_nodes[proxyId].CollidesWith = collidesWith;
		_nodes[proxyId].Height = 0;
		InsertLeaf(proxyId);
		return proxyId;
	}

	/// <summary>
	/// Destroy a proxy. This asserts if the id is invalid.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	public void RemoveProxy(int proxyId)
	{
		RemoveLeaf(proxyId);
		FreeNode(proxyId);
	}

	/// <summary>
	/// Move a proxy with a swepted AABB. If the proxy has moved outside of its fattened AABB,
	/// then the proxy is removed from the tree and re-inserted. Otherwise
	/// the function returns immediately.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <param name="aabb">The aabb.</param>
	/// <param name="displacement">The displacement.</param>
	/// <returns>true if the proxy was re-inserted.</returns>
	public bool MoveProxy(int proxyId, ref AABB aabb, Vector2 displacement)
	{
		if (_nodes[proxyId].AABB.Contains(ref aabb))
		{
			return false;
		}
		RemoveLeaf(proxyId);
		AABB b = aabb;
		Vector2 r = new Vector2(Settings.AABBExtension, Settings.AABBExtension);
		b.LowerBound -= r;
		b.UpperBound += r;
		Vector2 d = Settings.AABBMultiplier * displacement;
		if (d.X < 0f)
		{
			b.LowerBound.X += d.X;
		}
		else
		{
			b.UpperBound.X += d.X;
		}
		if (d.Y < 0f)
		{
			b.LowerBound.Y += d.Y;
		}
		else
		{
			b.UpperBound.Y += d.Y;
		}
		_nodes[proxyId].AABB = b;
		InsertLeaf(proxyId);
		return true;
	}

	/// <summary>
	/// Set proxy user data.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <param name="userData">The proxy user data.</param>
	public void SetUserData(int proxyId, T userData)
	{
		_nodes[proxyId].UserData = userData;
	}

	/// <summary>
	/// Get proxy user data.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <returns>the proxy user data or 0 if the id is invalid.</returns>
	public T GetUserData(int proxyId)
	{
		return _nodes[proxyId].UserData;
	}

	/// <summary>
	/// Get the fat AABB for a proxy.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <param name="fatAABB">The fat AABB.</param>
	public void GetFatAABB(int proxyId, out AABB fatAABB)
	{
		fatAABB = _nodes[proxyId].AABB;
	}

	/// <summary>
	/// Get the fat AABB for a proxy.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <returns>The fat AABB.</returns>
	public AABB GetFatAABB(int proxyId)
	{
		return _nodes[proxyId].AABB;
	}

	public Category GetCategories(int proxyId)
	{
		return _nodes[proxyId].Categories;
	}

	public void SetCategories(int proxyId, Category categories)
	{
		_nodes[proxyId].Categories = categories;
		proxyId = _nodes[proxyId].ParentOrNext;
		while (proxyId != -1)
		{
			int child1 = _nodes[proxyId].Child1;
			int child2 = _nodes[proxyId].Child2;
			categories = _nodes[child1].Categories | _nodes[child2].Categories;
			if (categories != _nodes[proxyId].Categories)
			{
				_nodes[proxyId].Categories = categories;
				proxyId = _nodes[proxyId].ParentOrNext;
				continue;
			}
			break;
		}
	}

	public Category GetCollidesWith(int proxyId)
	{
		return _nodes[proxyId].CollidesWith;
	}

	public void SetCollidesWith(int proxyId, Category collidesWith)
	{
		_nodes[proxyId].CollidesWith = collidesWith;
		proxyId = _nodes[proxyId].ParentOrNext;
		while (proxyId != -1)
		{
			int child1 = _nodes[proxyId].Child1;
			int child2 = _nodes[proxyId].Child2;
			collidesWith = _nodes[child1].CollidesWith | _nodes[child2].CollidesWith;
			if (collidesWith != _nodes[proxyId].CollidesWith)
			{
				_nodes[proxyId].CollidesWith = collidesWith;
				proxyId = _nodes[proxyId].ParentOrNext;
				continue;
			}
			break;
		}
	}

	/// <summary>
	/// Test overlap of fat AABBs.
	/// </summary>
	/// <param name="proxyIdA">The proxy id A.</param>
	/// <param name="proxyIdB">The proxy id B.</param>
	public bool TestFatAABBOverlap(int proxyIdA, int proxyIdB)
	{
		return AABB.TestOverlap(ref _nodes[proxyIdA].AABB, ref _nodes[proxyIdB].AABB);
	}

	/// <summary>
	/// Query an AABB for overlapping proxies. The callback class
	/// is called for each proxy that overlaps the supplied AABB.
	/// </summary>
	/// <param name="callback">The callback.</param>
	/// <param name="aabb">The aabb.</param>
	public void Query(Func<AABB, Category, int, object, bool> callback, ref AABB aabb, Category collidesWith, Category categories, out bool proceeded, object userData)
	{
		Stack<int> queryStack = _queryStack.Value;
		queryStack.Clear();
		queryStack.Push(_root);
		while (queryStack.Count > 0)
		{
			int nodeId = queryStack.Pop();
			if (nodeId == -1 || (_nodes[nodeId].Categories & collidesWith) == 0 || (_nodes[nodeId].CollidesWith & categories) == 0 || !AABB.TestOverlap(ref _nodes[nodeId].AABB, ref aabb))
			{
				continue;
			}
			if (_nodes[nodeId].IsLeaf())
			{
				if (!callback(aabb, collidesWith, nodeId, userData))
				{
					proceeded = false;
					return;
				}
			}
			else
			{
				queryStack.Push(_nodes[nodeId].Child1);
				queryStack.Push(_nodes[nodeId].Child2);
			}
		}
		proceeded = true;
	}

	/// <summary>
	/// Finds all of the overlapping pairs between the specified DynamicTrees.
	/// </summary>
	public static void QueryPairsBetween<TData>(DynamicTree<T> tree1, Transform t1, TData tree1Data, DynamicTree<T> tree2, Transform t2, TData tree2Data, Func<AABB, TData, Vector2> calculateDisplacement, Func<AABB, TData, Vector2> calculateReverseDisplacement, Action<T, T> callback)
	{
		if (tree1._root == -1 || tree2._root == -1)
		{
			return;
		}
		if (tree1._nodeCount > tree2._nodeCount)
		{
			Util.Swap(ref tree1, ref tree2);
			Util.Swap(ref t1, ref t2);
			Util.Swap(ref tree1Data, ref tree2Data);
		}
		Stack<(int, AABB, int, AABB)> stack = _queryPairsStack ?? (_queryPairsStack = new Stack<(int, AABB, int, AABB)>());
		AABB tree1aabb = tree1.RootAABB;
		_Transform(ref tree1aabb);
		stack.Push((tree1._root, tree1aabb, tree2._root, tree2.RootAABB));
		while (stack.Count > 0)
		{
			(int, AABB, int, AABB) tuple = stack.Pop();
			int i1 = tuple.Item1;
			AABB aabb1 = tuple.Item2;
			int i2 = tuple.Item3;
			AABB aabb2 = tuple.Item4;
			ref TreeNode<T> node1 = ref tree1._nodes[i1];
			ref TreeNode<T> node2 = ref tree2._nodes[i2];
			if (!_CheckCategories(in node1, in node2) || !AABB.TestOverlap(ref aabb1, ref aabb2))
			{
				continue;
			}
			if (node1.IsLeaf())
			{
				if (node2.IsLeaf())
				{
					callback(node1.UserData, node2.UserData);
				}
				else
				{
					_SplitAndPushNode(ref node1, ref node2);
				}
			}
			else if (node2.IsLeaf())
			{
				_SplitAndPushNode2(ref node1, ref node2);
			}
			else if (aabb1.Area >= aabb2.Area)
			{
				_SplitAndPushNode2(ref node1, ref node2);
			}
			else
			{
				_SplitAndPushNode(ref node1, ref node2);
			}
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			void _SplitAndPushNode(ref TreeNode<T> reference2, ref TreeNode<T> reference)
			{
				stack.Push((i1, aabb1, reference.Child1, tree2._nodes[reference.Child1].AABB));
				stack.Push((i1, aabb1, reference.Child2, tree2._nodes[reference.Child2].AABB));
			}
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			void _SplitAndPushNode2(ref TreeNode<T> reference, ref TreeNode<T> reference2)
			{
				AABB child1AABB = tree1._nodes[reference.Child1].AABB;
				_Transform(ref child1AABB);
				AABB child2AABB = tree1._nodes[reference.Child2].AABB;
				_Transform(ref child2AABB);
				stack.Push((reference.Child1, child1AABB, i2, aabb2));
				stack.Push((reference.Child2, child2AABB, i2, aabb2));
			}
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		static bool _CheckCategories(in TreeNode<T> reference, in TreeNode<T> reference2)
		{
			if ((reference.Categories & reference2.CollidesWith) != 0)
			{
				return (reference.CollidesWith & reference2.Categories) != 0;
			}
			return false;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		void _Transform(ref AABB reference)
		{
			AABB.Transform(ref t1, ref reference);
			Vector2 forwardDisplacement = calculateDisplacement(reference, tree1Data);
			Vector2 reverseDisplacement = calculateReverseDisplacement(reference, tree2Data);
			Vector2 netDisplacement = forwardDisplacement + reverseDisplacement;
			reference.Displace(netDisplacement);
			AABB.InvTransform(ref t2, ref reference);
		}
	}

	/// <summary>
	/// Ray-cast against the proxies in the tree. This relies on the callback
	/// to perform a exact ray-cast in the case were the proxy contains a Shape.
	/// The callback also performs the any collision filtering. This has performance
	/// roughly equal to k * log(n), where k is the number of collisions and n is the
	/// number of proxies in the tree.
	/// </summary>
	/// <param name="callback">A callback class that is called for each proxy that is hit by the ray.</param>
	/// <param name="input">The ray-cast input data. The ray extends from p1 to p1 + maxFraction * (p2 - p1).</param>
	public void RayCast(Func<RayCastInput, Category, int, object, float> callback, ref RayCastInput input, Category categories, out float maxFraction, object userData)
	{
		Vector2 p1 = input.Point1;
		Vector2 p2 = input.Point2;
		Vector2 r = p2 - p1;
		r = Vector2.Normalize(r);
		Vector2 absV = Vector2.Abs(new Vector2(0f - r.Y, r.X));
		maxFraction = input.MaxFraction;
		Vector2 radiusOffset = new Vector2(input.Radius, input.Radius);
		AABB segmentAABB = default;
		Vector2 t = p1 + maxFraction * (p2 - p1);
		segmentAABB.LowerBound = Vector2.Min(p1, t) - radiusOffset;
		segmentAABB.UpperBound = Vector2.Max(p1, t) + radiusOffset;
		Stack<int> raycastStack = _raycastStack.Value;
		raycastStack.Clear();
		raycastStack.Push(_root);
		RayCastInput subInput = default;
		while (raycastStack.Count > 0)
		{
			int nodeId = raycastStack.Pop();
			if (nodeId == -1 || (_nodes[nodeId].Categories & categories) == 0 || !AABB.TestOverlap(ref _nodes[nodeId].AABB, ref segmentAABB))
			{
				continue;
			}
			Vector2 c = _nodes[nodeId].AABB.Center;
			Vector2 h = _nodes[nodeId].AABB.Extents + radiusOffset * 2f;
			float separation = Mathx.Abs(Vector2.Dot(new Vector2(0f - r.Y, r.X), p1 - c)) - Vector2.Dot(absV, h);
			if (separation > 0f)
			{
				continue;
			}
			if (_nodes[nodeId].IsLeaf())
			{
				subInput.Point1 = input.Point1;
				subInput.Point2 = input.Point2;
				subInput.MaxFraction = maxFraction;
				subInput.Radius = input.Radius;
				float value = callback(subInput, categories, nodeId, userData);
				if (value == 0f)
				{
					maxFraction = value;
					break;
				}
				if (value > 0f)
				{
					maxFraction = value;
					Vector2 t2 = p1 + maxFraction * (p2 - p1);
					segmentAABB.LowerBound = Vector2.Min(p1, t2) - radiusOffset;
					segmentAABB.UpperBound = Vector2.Max(p1, t2) + radiusOffset;
				}
			}
			else
			{
				raycastStack.Push(_nodes[nodeId].Child1);
				raycastStack.Push(_nodes[nodeId].Child2);
			}
		}
	}

	private int AllocateNode()
	{
		if (_freeList == -1)
		{
			TreeNode<T>[] oldNodes = _nodes;
			_nodeCapacity *= 2;
			_nodes = new TreeNode<T>[_nodeCapacity];
			Array.Copy(oldNodes, _nodes, _nodeCount);
			for (int i = _nodeCount; i < _nodeCapacity - 1; i++)
			{
				_nodes[i].ParentOrNext = i + 1;
				_nodes[i].Height = -1;
			}
			_nodes[_nodeCapacity - 1].ParentOrNext = -1;
			_nodes[_nodeCapacity - 1].Height = -1;
			_freeList = _nodeCount;
		}
		int nodeId = _freeList;
		_freeList = _nodes[nodeId].ParentOrNext;
		_nodes[nodeId].ParentOrNext = -1;
		_nodes[nodeId].Child1 = -1;
		_nodes[nodeId].Child2 = -1;
		_nodes[nodeId].Height = 0;
		_nodes[nodeId].UserData = default;
		_nodeCount++;
		return nodeId;
	}

	private void FreeNode(int nodeId)
	{
		_nodes[nodeId].ParentOrNext = _freeList;
		_nodes[nodeId].Height = -1;
		_nodes[nodeId].UserData = default;
		_freeList = nodeId;
		_nodeCount--;
	}

	private void InsertLeaf(int leaf)
	{
		if (_root == -1)
		{
			_root = leaf;
			_nodes[_root].ParentOrNext = -1;
			return;
		}
		AABB leafAABB = _nodes[leaf].AABB;
		Category leafCategories = _nodes[leaf].Categories;
		Category leafCollidesWith = _nodes[leaf].CollidesWith;
		int index = _root;
		while (!_nodes[index].IsLeaf())
		{
			int child1 = _nodes[index].Child1;
			int child2 = _nodes[index].Child2;
			float area = _nodes[index].AABB.Perimeter;
			AABB combinedAABB = default;
			combinedAABB.Combine(ref _nodes[index].AABB, ref leafAABB);
			float combinedArea = combinedAABB.Perimeter;
			float cost = 2f * combinedArea;
			float inheritanceCost = 2f * (combinedArea - area);
			float cost2;
			if (_nodes[child1].IsLeaf())
			{
				AABB aabb = default;
				aabb.Combine(ref leafAABB, ref _nodes[child1].AABB);
				cost2 = aabb.Perimeter + inheritanceCost;
			}
			else
			{
				AABB aabb2 = default;
				aabb2.Combine(ref leafAABB, ref _nodes[child1].AABB);
				float oldArea = _nodes[child1].AABB.Perimeter;
				float newArea = aabb2.Perimeter;
				cost2 = newArea - oldArea + inheritanceCost;
			}
			float cost3;
			if (_nodes[child2].IsLeaf())
			{
				AABB aabb3 = default;
				aabb3.Combine(ref leafAABB, ref _nodes[child2].AABB);
				cost3 = aabb3.Perimeter + inheritanceCost;
			}
			else
			{
				AABB aabb4 = default;
				aabb4.Combine(ref leafAABB, ref _nodes[child2].AABB);
				float oldArea2 = _nodes[child2].AABB.Perimeter;
				float newArea2 = aabb4.Perimeter;
				cost3 = newArea2 - oldArea2 + inheritanceCost;
			}
			if (cost < cost2 && cost2 < cost3)
			{
				break;
			}
			index = ((!(cost2 < cost3)) ? child2 : child1);
		}
		int sibling = index;
		int oldParent = _nodes[sibling].ParentOrNext;
		int newParent = AllocateNode();
		_nodes[newParent].ParentOrNext = oldParent;
		_nodes[newParent].UserData = default;
		_nodes[newParent].AABB.Combine(ref leafAABB, ref _nodes[sibling].AABB);
		_nodes[newParent].Categories = leafCategories | _nodes[sibling].Categories;
		_nodes[newParent].CollidesWith = leafCollidesWith | _nodes[sibling].CollidesWith;
		_nodes[newParent].Height = _nodes[sibling].Height + 1;
		if (oldParent != -1)
		{
			if (_nodes[oldParent].Child1 == sibling)
			{
				_nodes[oldParent].Child1 = newParent;
			}
			else
			{
				_nodes[oldParent].Child2 = newParent;
			}
			_nodes[newParent].Child1 = sibling;
			_nodes[newParent].Child2 = leaf;
			_nodes[sibling].ParentOrNext = newParent;
			_nodes[leaf].ParentOrNext = newParent;
		}
		else
		{
			_nodes[newParent].Child1 = sibling;
			_nodes[newParent].Child2 = leaf;
			_nodes[sibling].ParentOrNext = newParent;
			_nodes[leaf].ParentOrNext = newParent;
			_root = newParent;
		}
		for (index = _nodes[leaf].ParentOrNext; index != -1; index = _nodes[index].ParentOrNext)
		{
			index = Balance(index);
			int child3 = _nodes[index].Child1;
			int child4 = _nodes[index].Child2;
			_nodes[index].Height = 1 + Mathx.Max(_nodes[child3].Height, _nodes[child4].Height);
			_nodes[index].AABB.Combine(ref _nodes[child3].AABB, ref _nodes[child4].AABB);
			_nodes[index].Categories = _nodes[child3].Categories | _nodes[child4].Categories;
			_nodes[index].CollidesWith = _nodes[child3].CollidesWith | _nodes[child4].CollidesWith;
		}
	}

	private void RemoveLeaf(int leaf)
	{
		if (leaf == _root)
		{
			_root = -1;
			return;
		}
		int parent = _nodes[leaf].ParentOrNext;
		int grandParent = _nodes[parent].ParentOrNext;
		int sibling = ((_nodes[parent].Child1 != leaf) ? _nodes[parent].Child1 : _nodes[parent].Child2);
		if (grandParent != -1)
		{
			if (_nodes[grandParent].Child1 == parent)
			{
				_nodes[grandParent].Child1 = sibling;
			}
			else
			{
				_nodes[grandParent].Child2 = sibling;
			}
			_nodes[sibling].ParentOrNext = grandParent;
			FreeNode(parent);
			int index;
			for (index = grandParent; index != -1; index = _nodes[index].ParentOrNext)
			{
				index = Balance(index);
				int child1 = _nodes[index].Child1;
				int child2 = _nodes[index].Child2;
				_nodes[index].AABB.Combine(ref _nodes[child1].AABB, ref _nodes[child2].AABB);
				_nodes[index].Categories = _nodes[child1].Categories | _nodes[child2].Categories;
				_nodes[index].CollidesWith = _nodes[child1].CollidesWith | _nodes[child2].CollidesWith;
				_nodes[index].Height = 1 + Mathx.Max(_nodes[child1].Height, _nodes[child2].Height);
			}
		}
		else
		{
			_root = sibling;
			_nodes[sibling].ParentOrNext = -1;
			FreeNode(parent);
		}
	}

	/// <summary>
	/// Perform a left or right rotation if node A is imbalanced.
	/// </summary>
	/// <param name="iA"></param>
	/// <returns>the new root index.</returns>
	private int Balance(int iA)
	{
		if (_nodes[iA].IsLeaf() || _nodes[iA].Height < 2)
		{
			return iA;
		}
		int iB = _nodes[iA].Child1;
		int iC = _nodes[iA].Child2;
		int balance = _nodes[iC].Height - _nodes[iB].Height;
		if (balance > 1)
		{
			int iF = _nodes[iC].Child1;
			int iG = _nodes[iC].Child2;
			_nodes[iC].Child1 = iA;
			_nodes[iC].ParentOrNext = _nodes[iA].ParentOrNext;
			_nodes[iA].ParentOrNext = iC;
			if (_nodes[iC].ParentOrNext != -1)
			{
				if (_nodes[_nodes[iC].ParentOrNext].Child1 == iA)
				{
					_nodes[_nodes[iC].ParentOrNext].Child1 = iC;
				}
				else
				{
					_nodes[_nodes[iC].ParentOrNext].Child2 = iC;
				}
			}
			else
			{
				_root = iC;
			}
			if (_nodes[iF].Height > _nodes[iG].Height)
			{
				_nodes[iC].Child2 = iF;
				_nodes[iA].Child2 = iG;
				_nodes[iG].ParentOrNext = iA;
				_nodes[iA].AABB.Combine(ref _nodes[iB].AABB, ref _nodes[iG].AABB);
				_nodes[iA].Categories = _nodes[iB].Categories | _nodes[iG].Categories;
				_nodes[iA].CollidesWith = _nodes[iB].CollidesWith | _nodes[iG].CollidesWith;
				_nodes[iC].AABB.Combine(ref _nodes[iA].AABB, ref _nodes[iF].AABB);
				_nodes[iC].Categories = _nodes[iA].Categories | _nodes[iF].Categories;
				_nodes[iC].CollidesWith = _nodes[iA].CollidesWith | _nodes[iF].CollidesWith;
				_nodes[iA].Height = 1 + Mathx.Max(_nodes[iB].Height, _nodes[iG].Height);
				_nodes[iC].Height = 1 + Mathx.Max(_nodes[iA].Height, _nodes[iF].Height);
			}
			else
			{
				_nodes[iC].Child2 = iG;
				_nodes[iA].Child2 = iF;
				_nodes[iF].ParentOrNext = iA;
				_nodes[iA].AABB.Combine(ref _nodes[iB].AABB, ref _nodes[iF].AABB);
				_nodes[iA].Categories = _nodes[iB].Categories | _nodes[iF].Categories;
				_nodes[iA].CollidesWith = _nodes[iB].CollidesWith | _nodes[iF].CollidesWith;
				_nodes[iC].AABB.Combine(ref _nodes[iA].AABB, ref _nodes[iG].AABB);
				_nodes[iC].Categories = _nodes[iA].Categories | _nodes[iG].Categories;
				_nodes[iC].CollidesWith = _nodes[iA].CollidesWith | _nodes[iG].CollidesWith;
				_nodes[iA].Height = 1 + Mathx.Max(_nodes[iB].Height, _nodes[iF].Height);
				_nodes[iC].Height = 1 + Mathx.Max(_nodes[iA].Height, _nodes[iG].Height);
			}
			return iC;
		}
		if (balance < -1)
		{
			int iD = _nodes[iB].Child1;
			int iE = _nodes[iB].Child2;
			_nodes[iB].Child1 = iA;
			_nodes[iB].ParentOrNext = _nodes[iA].ParentOrNext;
			_nodes[iA].ParentOrNext = iB;
			if (_nodes[iB].ParentOrNext != -1)
			{
				if (_nodes[_nodes[iB].ParentOrNext].Child1 == iA)
				{
					_nodes[_nodes[iB].ParentOrNext].Child1 = iB;
				}
				else
				{
					_nodes[_nodes[iB].ParentOrNext].Child2 = iB;
				}
			}
			else
			{
				_root = iB;
			}
			if (_nodes[iD].Height > _nodes[iE].Height)
			{
				_nodes[iB].Child2 = iD;
				_nodes[iA].Child1 = iE;
				_nodes[iE].ParentOrNext = iA;
				_nodes[iA].AABB.Combine(ref _nodes[iC].AABB, ref _nodes[iE].AABB);
				_nodes[iA].Categories = _nodes[iC].Categories | _nodes[iE].Categories;
				_nodes[iA].CollidesWith = _nodes[iC].CollidesWith | _nodes[iE].CollidesWith;
				_nodes[iB].AABB.Combine(ref _nodes[iA].AABB, ref _nodes[iD].AABB);
				_nodes[iB].Categories = _nodes[iA].Categories | _nodes[iD].Categories;
				_nodes[iB].CollidesWith = _nodes[iA].CollidesWith | _nodes[iD].CollidesWith;
				_nodes[iA].Height = 1 + Mathx.Max(_nodes[iC].Height, _nodes[iE].Height);
				_nodes[iB].Height = 1 + Mathx.Max(_nodes[iA].Height, _nodes[iD].Height);
			}
			else
			{
				_nodes[iB].Child2 = iE;
				_nodes[iA].Child1 = iD;
				_nodes[iD].ParentOrNext = iA;
				_nodes[iA].AABB.Combine(ref _nodes[iC].AABB, ref _nodes[iD].AABB);
				_nodes[iA].Categories = _nodes[iC].Categories | _nodes[iD].Categories;
				_nodes[iA].CollidesWith = _nodes[iC].CollidesWith | _nodes[iD].CollidesWith;
				_nodes[iB].AABB.Combine(ref _nodes[iA].AABB, ref _nodes[iE].AABB);
				_nodes[iB].Categories = _nodes[iA].Categories | _nodes[iE].Categories;
				_nodes[iB].CollidesWith = _nodes[iA].CollidesWith | _nodes[iE].CollidesWith;
				_nodes[iA].Height = 1 + Mathx.Max(_nodes[iC].Height, _nodes[iD].Height);
				_nodes[iB].Height = 1 + Mathx.Max(_nodes[iA].Height, _nodes[iE].Height);
			}
			return iB;
		}
		return iA;
	}

	/// <summary>
	/// Compute the height of a sub-tree.
	/// </summary>
	/// <param name="nodeId">The node id to use as parent.</param>
	/// <returns>The height of the tree.</returns>
	public int ComputeHeight(int nodeId)
	{
		if (_nodes[nodeId].IsLeaf())
		{
			return 0;
		}
		int height1 = ComputeHeight(_nodes[nodeId].Child1);
		int height2 = ComputeHeight(_nodes[nodeId].Child2);
		return 1 + Mathx.Max(height1, height2);
	}

	/// <summary>
	/// Compute the height of the entire tree.
	/// </summary>
	/// <returns>The height of the tree.</returns>
	public int ComputeHeight()
	{
		return ComputeHeight(_root);
	}

	public void ValidateStructure(int index)
	{
		if (index != -1)
		{
			_ = _root;
			int child1 = _nodes[index].Child1;
			int child2 = _nodes[index].Child2;
			if (!_nodes[index].IsLeaf())
			{
				ValidateStructure(child1);
				ValidateStructure(child2);
			}
		}
	}

	public void ValidateMetrics(int index)
	{
		if (index != -1)
		{
			int child1 = _nodes[index].Child1;
			int child2 = _nodes[index].Child2;
			if (!_nodes[index].IsLeaf())
			{
				int height1 = _nodes[child1].Height;
				int height2 = _nodes[child2].Height;
				int height3 = 1 + Mathx.Max(height1, height2);
				default(AABB).Combine(ref _nodes[child1].AABB, ref _nodes[child2].AABB);
				ValidateMetrics(child1);
				ValidateMetrics(child2);
			}
		}
	}

	/// <summary>
	/// Validate this tree. For testing.
	/// </summary>
	public void Validate()
	{
		ValidateStructure(_root);
		ValidateMetrics(_root);
		int freeCount = 0;
		int freeIndex = _freeList;
		while (freeIndex != -1)
		{
			freeIndex = _nodes[freeIndex].ParentOrNext;
			freeCount++;
		}
	}

	/// <summary>
	/// Build an optimal tree. Very expensive. For testing.
	/// </summary>
	public void RebuildBottomUp()
	{
		int[] nodes = new int[_nodeCount];
		int count = 0;
		for (int i = 0; i < _nodeCapacity; i++)
		{
			if (_nodes[i].Height >= 0)
			{
				if (_nodes[i].IsLeaf())
				{
					_nodes[i].ParentOrNext = -1;
					nodes[count] = i;
					count++;
				}
				else
				{
					FreeNode(i);
				}
			}
		}
		while (count > 1)
		{
			float minCost = float.MaxValue;
			int iMin = -1;
			int jMin = -1;
			for (int j = 0; j < count; j++)
			{
				AABB AABBi = _nodes[nodes[j]].AABB;
				for (int k = j + 1; k < count; k++)
				{
					AABB AABBj = _nodes[nodes[k]].AABB;
					AABB b = default;
					b.Combine(ref AABBi, ref AABBj);
					float cost = b.Perimeter;
					if (cost < minCost)
					{
						iMin = j;
						jMin = k;
						minCost = cost;
					}
				}
			}
			int index1 = nodes[iMin];
			int index2 = nodes[jMin];
			int parentIndex = AllocateNode();
			_nodes[parentIndex].Child1 = index1;
			_nodes[parentIndex].Child2 = index2;
			_nodes[parentIndex].Height = 1 + Mathx.Max(_nodes[index1].Height, _nodes[index2].Height);
			_nodes[parentIndex].AABB.Combine(ref _nodes[index1].AABB, ref _nodes[index2].AABB);
			_nodes[parentIndex].Categories = _nodes[index1].Categories | _nodes[index2].Categories;
			_nodes[parentIndex].CollidesWith = _nodes[index1].CollidesWith | _nodes[index2].CollidesWith;
			_nodes[parentIndex].ParentOrNext = -1;
			_nodes[index1].ParentOrNext = parentIndex;
			_nodes[index2].ParentOrNext = parentIndex;
			nodes[jMin] = nodes[count - 1];
			nodes[iMin] = parentIndex;
			count--;
		}
		_root = nodes[0];
		Validate();
	}

	/// <summary>
	/// Shift the origin of the nodes
	/// </summary>
	/// <param name="newOrigin">The displacement to use.</param>
	public void ShiftOrigin(Vector2 newOrigin)
	{
		for (int i = 0; i < _nodeCapacity; i++)
		{
			_nodes[i].AABB.LowerBound -= newOrigin;
			_nodes[i].AABB.UpperBound -= newOrigin;
		}
	}
}
