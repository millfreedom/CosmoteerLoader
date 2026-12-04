using System;

namespace Halfling.Physics2D.Collision;

internal struct Pair : IComparable<Pair>
{
	public int ProxyIdA;

	public int ProxyIdB;

	public int CompareTo(Pair other)
	{
		if (ProxyIdB < other.ProxyIdB)
		{
			return -1;
		}
		if (ProxyIdB == other.ProxyIdB)
		{
			if (ProxyIdA < other.ProxyIdA)
			{
				return -1;
			}
			if (ProxyIdA == other.ProxyIdA)
			{
				return 0;
			}
		}
		return 1;
	}
}
