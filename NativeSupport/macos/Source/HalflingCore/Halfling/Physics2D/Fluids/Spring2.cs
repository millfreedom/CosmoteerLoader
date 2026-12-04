using System.Numerics;

namespace Halfling.Physics2D.Fluids;

public class Spring2
{
	public float CurrentDistance;

	public Particle PA;

	public Particle PB;

	public float RestLength;

	public Spring2(Particle pa, Particle pb, float restLength)
	{
		PA = pa;
		PB = pb;
		RestLength = restLength;
	}

	public void Update()
	{
		CurrentDistance = Vector2.Distance(PA.Position, PB.Position);
	}

	public bool Contains(Particle p)
	{
		if (PA.GetHashCode() != p.GetHashCode())
		{
			return PB.GetHashCode() == p.GetHashCode();
		}
		return true;
	}
}
