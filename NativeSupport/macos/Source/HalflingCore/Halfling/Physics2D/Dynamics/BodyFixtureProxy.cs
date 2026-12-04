using Halfling.Physics2D.Collision;

namespace Halfling.Physics2D.Dynamics;

/// <summary>
/// This proxy is used internally to connect bodies to the broad-phase.
/// </summary>
public struct BodyFixtureProxy : IProxy
{
	public AABB AABB;

	public int ChildIndex;

	public Body Body;

	public Fixture Fixture;

	public int ProxyId;

	AABB IProxy.AABB => AABB;

	int IProxy.ProxyId => ProxyId;
}
