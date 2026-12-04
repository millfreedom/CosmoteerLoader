using System.Numerics;

namespace Halfling.Physics2D.Fluids;

public class Spring
{
	public FluidParticle P0;

	public FluidParticle P1;

	public bool Active { get; set; }

	public float RestLength { get; set; }

	public Spring(FluidParticle p0, FluidParticle p1)
	{
		Active = true;
		P0 = p0;
		P1 = p1;
	}

	public void Update(float timeStep, float kSpring, float influenceRadius)
	{
		if (Active)
		{
			Vector2 dir = P1.Position - P0.Position;
			float distance = dir.Length();
			dir = Vector2.Normalize(dir);
			if (distance < 0.5f * influenceRadius)
			{
				Active = false;
				return;
			}
			if (RestLength > influenceRadius)
			{
				Active = false;
				return;
			}
			float displacement = timeStep * timeStep * kSpring * (1f - RestLength / influenceRadius) * (RestLength - distance) * 0.5f;
			dir *= displacement;
			P0.Position -= dir;
			P1.Position += dir;
		}
	}
}
