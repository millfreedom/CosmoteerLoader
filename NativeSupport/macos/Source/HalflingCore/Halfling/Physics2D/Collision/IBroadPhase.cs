using System;
using System.Numerics;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Collision;

public interface IBroadPhase<TProxy>
{
	int ProxyCount { get; }

	void UpdatePairs(BroadphaseDelegate<TProxy> callback);

	bool TestOverlap(int proxyIdA, int proxyIdB);

	int AddProxy(ref AABB aabb, Category categories, Category collidesWith);

	void RemoveProxy(int proxyId);

	void MoveProxy(int proxyId, ref AABB aabb, Vector2 displacement);

	void SetProxy(int proxyId, ref TProxy proxy);

	TProxy GetProxy(int proxyId);

	void TouchProxy(int proxyId);

	void GetFatAABB(int proxyId, out AABB aabb);

	void Query(Func<AABB, Category, int, object, bool> callback, ref AABB aabb, Category categories, out bool proceeded, object userData);

	void RayCast(Func<RayCastInput, Category, int, object, float> callback, ref RayCastInput input, Category categories, out float maxFraction, object userData);

	void ShiftOrigin(Vector2 newOrigin);

	void SetCategories(int proxyId, Category categories);

	void SetCollidesWith(int proxyId, Category collidesWith);
}
