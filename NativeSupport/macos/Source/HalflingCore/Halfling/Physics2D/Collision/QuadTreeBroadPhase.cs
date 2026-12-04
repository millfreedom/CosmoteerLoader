using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Collision;

public class QuadTreeBroadPhase<TProxy> : IBroadPhase<TProxy> where TProxy : IProxy
{
	private const int TreeUpdateThresh = 10000;

	private int _currId;

	private Dictionary<int, Element<TProxy>> _idRegister;

	private List<Element<TProxy>> _moveBuffer;

	private List<Pair> _pairBuffer;

	private QuadTree<TProxy> _quadTree;

	private int _treeMoveNum;

	/// <summary>
	///  The number of proxies
	/// </summary>
	public int ProxyCount => _idRegister.Count;

	/// <summary>
	/// Creates a new quad tree broadphase with the specified span.
	/// </summary>
	/// <param name="span">the maximum span of the tree (world size)</param>
	public QuadTreeBroadPhase(AABB span)
	{
		_quadTree = new QuadTree<TProxy>(span, 5, 10);
		_idRegister = new Dictionary<int, Element<TProxy>>();
		_moveBuffer = new List<Element<TProxy>>();
		_pairBuffer = new List<Pair>();
	}

	public void GetFatAABB(int proxyID, out AABB aabb)
	{
		if (_idRegister.ContainsKey(proxyID))
		{
			aabb = _idRegister[proxyID].Span;
			return;
		}
		throw new KeyNotFoundException("proxyID not found in register");
	}

	public void UpdatePairs(BroadphaseDelegate<TProxy> callback)
	{
		_pairBuffer.Clear();
		foreach (Element<TProxy> qtnode in _moveBuffer)
		{
			Query((AABB aabb, Category Category, int proxyID, object userData) => PairBufferQueryCallback(proxyID, qtnode.Value.ProxyId), ref qtnode.Span, Category.All, out var _, null);
		}
		_moveBuffer.Clear();
		_pairBuffer.Sort();
		int i = 0;
		while (i < _pairBuffer.Count)
		{
			Pair primaryPair = _pairBuffer[i];
			TProxy proxyA = GetProxy(primaryPair.ProxyIdA);
			TProxy proxyB = GetProxy(primaryPair.ProxyIdB);
			callback(ref proxyA, ref proxyB);
			for (i++; i < _pairBuffer.Count && _pairBuffer[i].ProxyIdA == primaryPair.ProxyIdA && _pairBuffer[i].ProxyIdB == primaryPair.ProxyIdB; i++)
			{
			}
		}
	}

	/// <summary>
	/// Test overlap of fat AABBs.
	/// </summary>
	/// <param name="proxyIdA">The proxy id A.</param>
	/// <param name="proxyIdB">The proxy id B.</param>
	/// <returns></returns>
	public bool TestOverlap(int proxyIdA, int proxyIdB)
	{
		GetFatAABB(proxyIdA, out var aabb1);
		GetFatAABB(proxyIdB, out var aabb2);
		return AABB.TestOverlap(ref aabb1, ref aabb2);
	}

	public int AddProxy(ref AABB uaabb, Category categories, Category collidesWith)
	{
		int proxyId = _currId++;
		AABB aabb = Fatten(ref uaabb);
		Element<TProxy> qtnode = new Element<TProxy>(aabb);
		_idRegister.Add(proxyId, qtnode);
		_quadTree.AddNode(qtnode);
		return proxyId;
	}

	public void RemoveProxy(int proxyId)
	{
		if (_idRegister.ContainsKey(proxyId))
		{
			Element<TProxy> qtnode = _idRegister[proxyId];
			UnbufferMove(qtnode);
			_idRegister.Remove(proxyId);
			_quadTree.RemoveNode(qtnode);
			return;
		}
		throw new KeyNotFoundException("proxyID not found in register");
	}

	public void MoveProxy(int proxyId, ref AABB aabb, Vector2 displacement)
	{
		GetFatAABB(proxyId, out var fatAABB);
		if (!fatAABB.Contains(ref aabb))
		{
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
			Element<TProxy> qtnode = _idRegister[proxyId];
			qtnode.Span = b;
			ReinsertNode(qtnode);
			BufferMove(qtnode);
		}
	}

	public void SetProxy(int proxyId, ref TProxy proxy)
	{
		_idRegister[proxyId].Value = proxy;
	}

	public TProxy GetProxy(int proxyId)
	{
		if (_idRegister.ContainsKey(proxyId))
		{
			return _idRegister[proxyId].Value;
		}
		throw new KeyNotFoundException("proxyID not found in register");
	}

	public void TouchProxy(int proxyId)
	{
		if (_idRegister.ContainsKey(proxyId))
		{
			BufferMove(_idRegister[proxyId]);
			return;
		}
		throw new KeyNotFoundException("proxyID not found in register");
	}

	public void Query(Func<AABB, Category, int, object, bool> callback, ref AABB aabb, Category categories, out bool proceeded, object userData)
	{
		_quadTree.QueryAABB(TransformPredicate(callback), ref aabb, out proceeded, userData);
	}

	public void RayCast(Func<RayCastInput, Category, int, object, float> callback, ref RayCastInput input, Category categories, out float maxFraction, object userData)
	{
		_quadTree.RayCast(TransformRayCallback(callback), ref input, out maxFraction, userData);
	}

	public void ShiftOrigin(Vector2 newOrigin)
	{
	}

	private AABB Fatten(ref AABB aabb)
	{
		Vector2 r = new Vector2(Settings.AABBExtension, Settings.AABBExtension);
		return new AABB(aabb.LowerBound - r, aabb.UpperBound + r);
	}

	private Func<Element<TProxy>, object, bool> TransformPredicate(Func<AABB, Category, int, object, bool> idPredicate)
	{
		return (Element<TProxy> qtnode, object userData) => idPredicate(qtnode.Value.AABB, Category.All, qtnode.Value.ProxyId, userData);
	}

	private Func<RayCastInput, Element<TProxy>, object, float> TransformRayCallback(Func<RayCastInput, Category, int, object, float> callback)
	{
		return (RayCastInput input, Element<TProxy> qtnode, object userData) => callback(input, Category.All, qtnode.Value.ProxyId, userData);
	}

	private bool PairBufferQueryCallback(int proxyId, int baseId)
	{
		if (proxyId == baseId)
		{
			return true;
		}
		Pair p = new Pair
		{
			ProxyIdA = Mathx.Min(proxyId, baseId),
			ProxyIdB = Mathx.Max(proxyId, baseId)
		};
		_pairBuffer.Add(p);
		return true;
	}

	private void ReconstructTree()
	{
		_quadTree.Clear();
		foreach (Element<TProxy> elem in _idRegister.Values)
		{
			_quadTree.AddNode(elem);
		}
	}

	private void ReinsertNode(Element<TProxy> qtnode)
	{
		_quadTree.RemoveNode(qtnode);
		_quadTree.AddNode(qtnode);
		if (++_treeMoveNum > 10000)
		{
			ReconstructTree();
			_treeMoveNum = 0;
		}
	}

	private void BufferMove(Element<TProxy> proxy)
	{
		_moveBuffer.Add(proxy);
	}

	private void UnbufferMove(Element<TProxy> proxy)
	{
		_moveBuffer.Remove(proxy);
	}

	public void SetCategories(int proxyId, Category categories)
	{
	}

	public void SetCollidesWith(int proxyId, Category collidesWith)
	{
	}
}
