using System;
using System.Numerics;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// The broad-phase is used for computing pairs and performing volume queries and ray casts.
/// This broad-phase does not persist pairs. Instead, this reports potentially new pairs.
/// It is up to the client to consume the new pairs and to track subsequent overlap.
/// </summary>
public class DynamicTreeBroadPhase<TProxy> : IBroadPhase<TProxy> where TProxy : IProxy
{
	private const int NullProxy = -1;

	private int[] _moveBuffer;

	private int _moveCapacity;

	private int _moveCount;

	private Pair[] _pairBuffer;

	private int _pairCapacity;

	private int _pairCount;

	private int _proxyCount;

	private Func<AABB, Category, int, object, bool> _queryCallback;

	private int _queryProxyId;

	private DynamicTree<TProxy> _tree = new DynamicTree<TProxy>();

	/// <summary>
	/// Get the number of proxies.
	/// </summary>
	/// <value>The proxy count.</value>
	public int ProxyCount => _proxyCount;

	/// <summary>
	/// Get the tree quality based on the area of the tree.
	/// </summary>
	public float TreeQuality => _tree.AreaRatio;

	/// <summary>
	/// Gets the balance of the tree.
	/// </summary>
	public int TreeBalance => _tree.MaxBalance;

	/// <summary>
	/// Gets the height of the tree.
	/// </summary>
	public int TreeHeight => _tree.Height;

	/// <summary>
	/// Constructs a new broad phase based on the dynamic tree implementation
	/// </summary>
	public DynamicTreeBroadPhase()
	{
		_queryCallback = QueryCallback;
		_proxyCount = 0;
		_pairCapacity = 16;
		_pairCount = 0;
		_pairBuffer = new Pair[_pairCapacity];
		_moveCapacity = 16;
		_moveCount = 0;
		_moveBuffer = new int[_moveCapacity];
	}

	/// <summary>
	/// Create a proxy with an initial AABB. Pairs are not reported until
	/// UpdatePairs is called.
	/// </summary>
	/// <returns></returns>
	public int AddProxy(ref AABB aabb, Category categories, Category collidesWith)
	{
		int proxyId = _tree.AddProxy(ref aabb, categories, collidesWith);
		_proxyCount++;
		BufferMove(proxyId);
		return proxyId;
	}

	/// <summary>
	/// Destroy a proxy. It is up to the client to remove any pairs.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	public void RemoveProxy(int proxyId)
	{
		UnBufferMove(proxyId);
		_proxyCount--;
		_tree.RemoveProxy(proxyId);
	}

	public void MoveProxy(int proxyId, ref AABB aabb, Vector2 displacement)
	{
		_tree.MoveProxy(proxyId, ref aabb, displacement);
		BufferMove(proxyId);
	}

	public void TouchProxy(int proxyId)
	{
		BufferMove(proxyId);
	}

	private void BufferMove(int proxyId)
	{
		if (_moveCount == _moveCapacity)
		{
			int[] oldBuffer = _moveBuffer;
			_moveCapacity *= 2;
			_moveBuffer = new int[_moveCapacity];
			Array.Copy(oldBuffer, _moveBuffer, _moveCount);
		}
		_moveBuffer[_moveCount] = proxyId;
		_moveCount++;
	}

	private void UnBufferMove(int proxyId)
	{
		for (int i = 0; i < _moveCount; i++)
		{
			if (_moveBuffer[i] == proxyId)
			{
				_moveBuffer[i] = -1;
			}
		}
	}

	/// <summary>
	/// This is called from DynamicTree.Query when we are gathering pairs.
	/// </summary>
	/// <param name="proxyId"></param>
	/// <returns></returns>
	private bool QueryCallback(AABB aabb, Category category, int proxyId, object userData)
	{
		if (proxyId == _queryProxyId)
		{
			return true;
		}
		if (_pairCount == _pairCapacity)
		{
			Pair[] oldBuffer = _pairBuffer;
			_pairCapacity *= 2;
			_pairBuffer = new Pair[_pairCapacity];
			Array.Copy(oldBuffer, _pairBuffer, _pairCount);
		}
		_pairBuffer[_pairCount].ProxyIdA = Mathx.Min(proxyId, _queryProxyId);
		_pairBuffer[_pairCount].ProxyIdB = Mathx.Max(proxyId, _queryProxyId);
		_pairCount++;
		return true;
	}

	/// <summary>
	/// Get the AABB for a proxy.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <param name="aabb">The aabb.</param>
	public void GetFatAABB(int proxyId, out AABB aabb)
	{
		_tree.GetFatAABB(proxyId, out aabb);
	}

	public void SetProxy(int proxyId, ref TProxy proxy)
	{
		_tree.SetUserData(proxyId, proxy);
	}

	/// <summary>
	/// Get user data from a proxy. Returns null if the id is invalid.
	/// </summary>
	/// <param name="proxyId">The proxy id.</param>
	/// <returns></returns>
	public TProxy GetProxy(int proxyId)
	{
		return _tree.GetUserData(proxyId);
	}

	/// <summary>
	/// Test overlap of fat AABBs.
	/// </summary>
	/// <param name="proxyIdA">The proxy id A.</param>
	/// <param name="proxyIdB">The proxy id B.</param>
	/// <returns></returns>
	public bool TestOverlap(int proxyIdA, int proxyIdB)
	{
		return _tree.TestFatAABBOverlap(proxyIdA, proxyIdB);
	}

	/// <summary>
	/// Update the pairs. This results in pair callbacks. This can only add pairs.
	/// </summary>
	/// <param name="callback">The callback.</param>
	public void UpdatePairs(BroadphaseDelegate<TProxy> callback)
	{
		_pairCount = 0;
		for (int j = 0; j < _moveCount; j++)
		{
			_queryProxyId = _moveBuffer[j];
			if (_queryProxyId != -1)
			{
				AABB fatAABB = _tree.GetFatAABB(_queryProxyId);
				Category collidesWith = _tree.GetCollidesWith(_queryProxyId);
				Category categories = _tree.GetCategories(_queryProxyId);
				_tree.Query(_queryCallback, ref fatAABB, collidesWith, categories, out var _, null);
			}
		}
		_moveCount = 0;
		Array.Sort(_pairBuffer, 0, _pairCount);
		int i = 0;
		while (i < _pairCount)
		{
			Pair primaryPair = _pairBuffer[i];
			TProxy proxyA = GetProxy(primaryPair.ProxyIdA);
			TProxy proxyB = GetProxy(primaryPair.ProxyIdB);
			callback(ref proxyA, ref proxyB);
			for (i++; i < _pairCount; i++)
			{
				Pair pair = _pairBuffer[i];
				if (pair.ProxyIdA != primaryPair.ProxyIdA || pair.ProxyIdB != primaryPair.ProxyIdB)
				{
					break;
				}
			}
		}
	}

	/// <summary>
	/// Query an AABB for overlapping proxies. The callback class
	/// is called for each proxy that overlaps the supplied AABB.
	/// </summary>
	/// <param name="callback">The callback.</param>
	/// <param name="aabb">The aabb.</param>
	public void Query(Func<AABB, Category, int, object, bool> callback, ref AABB aabb, Category categories, out bool proceeded, object userData)
	{
		_tree.Query(callback, ref aabb, categories, Category.All, out proceeded, userData);
	}

	/// <summary>
	/// Ray-cast against the proxies in the tree. This relies on the callback
	/// to perform a exact ray-cast in the case were the proxy contains a shape.
	/// The callback also performs the any collision filtering. This has performance
	/// roughly equal to k * log(n), where k is the number of collisions and n is the
	/// number of proxies in the tree.
	/// </summary>
	/// <param name="callback">A callback class that is called for each proxy that is hit by the ray.</param>
	/// <param name="input">The ray-cast input data. The ray extends from p1 to p1 + maxFraction * (p2 - p1).</param>
	public void RayCast(Func<RayCastInput, Category, int, object, float> callback, ref RayCastInput input, Category categories, out float maxFraction, object userData)
	{
		_tree.RayCast(callback, ref input, categories, out maxFraction, userData);
	}

	public void ShiftOrigin(Vector2 newOrigin)
	{
		_tree.ShiftOrigin(newOrigin);
	}

	public void SetCategories(int proxyId, Category categories)
	{
		_tree.SetCategories(proxyId, categories);
	}

	public void SetCollidesWith(int proxyId, Category collidesWith)
	{
		_tree.SetCollidesWith(proxyId, collidesWith);
	}
}
