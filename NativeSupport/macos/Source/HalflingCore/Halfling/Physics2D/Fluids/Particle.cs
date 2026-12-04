using System.Numerics;

namespace Halfling.Physics2D.Fluids;

public class Particle
{
	public float Density;

	public float NearDensity;

	public float NearPressure;

	public Vector2 Position = new Vector2(0f, 0f);

	public float Pressure;

	public Vector2 PreviousPosition = new Vector2(0f, 0f);

	public Vector2 Velocity = new Vector2(0f, 0f);

	public Particle(float posX, float posY)
	{
		Position = new Vector2(posX, posY);
	}
}
