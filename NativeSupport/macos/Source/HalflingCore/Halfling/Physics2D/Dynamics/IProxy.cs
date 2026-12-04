using Halfling.Physics2D.Collision;

namespace Halfling.Physics2D.Dynamics;

public interface IProxy
{
	AABB AABB { get; }

	int ProxyId { get; }
}
