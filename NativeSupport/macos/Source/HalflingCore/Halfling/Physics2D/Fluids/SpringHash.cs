using System.Collections.Generic;

namespace Halfling.Physics2D.Fluids;

public class SpringHash : IEqualityComparer<SpringHash>
{
	public FluidParticle P0;

	public FluidParticle P1;

	public bool Equals(SpringHash? lhs, SpringHash? rhs)
	{
		if (lhs.P0.Index != rhs.P0.Index || lhs.P1.Index != rhs.P1.Index)
		{
			if (lhs.P0.Index == rhs.P1.Index)
			{
				return lhs.P1.Index == rhs.P0.Index;
			}
			return false;
		}
		return true;
	}

	public int GetHashCode(SpringHash s)
	{
		return (s.P0.Index * 73856093) ^ (s.P1.Index * 19349663) ^ (s.P0.Index * 19349663) ^ (s.P1.Index * 73856093);
	}
}
