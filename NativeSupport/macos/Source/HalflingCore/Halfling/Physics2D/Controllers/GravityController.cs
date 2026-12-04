using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Controllers;

public class GravityController : Controller
{
	public float MinRadius { get; set; }

	public float MaxRadius { get; set; }

	public float Strength { get; set; }

	public GravityType GravityType { get; set; }

	public List<Body> Bodies { get; set; }

	public List<Vector2> Points { get; set; }

	public GravityController(float strength)
	{
		Strength = strength;
		MaxRadius = float.MaxValue;
		GravityType = GravityType.DistanceSquared;
		Points = new List<Vector2>();
		Bodies = new List<Body>();
	}

	public GravityController(float strength, float maxRadius, float minRadius)
	{
		MinRadius = minRadius;
		MaxRadius = maxRadius;
		Strength = strength;
		GravityType = GravityType.DistanceSquared;
		Points = new List<Vector2>();
		Bodies = new List<Body>();
	}

	public override void Update(float dt)
	{
		Vector2 f = Vector2.Zero;
		foreach (Body worldBody in World.BodyList)
		{
			if (!IsActiveOn(worldBody))
			{
				continue;
			}
			foreach (Body controllerBody in Bodies)
			{
				if (worldBody == controllerBody || (worldBody.BodyType == BodyType.Static && controllerBody.BodyType == BodyType.Static) || !controllerBody.Enabled)
				{
					continue;
				}
				Vector2 d = controllerBody.Position - worldBody.Position;
				float r2 = d.LengthSquared();
				if (!(r2 <= 1.1920929E-07f) && !(r2 > MaxRadius * MaxRadius) && !(r2 < MinRadius * MinRadius))
				{
					switch (GravityType)
					{
					case GravityType.DistanceSquared:
						f = Strength / r2 * worldBody.Mass * controllerBody.Mass * d;
						break;
					case GravityType.Linear:
						f = Strength / Mathx.Sqrt(r2) * worldBody.Mass * controllerBody.Mass * d;
						break;
					}
					worldBody.ApplyForce(ref f);
				}
			}
			foreach (Vector2 point in Points)
			{
				Vector2 d2 = point - worldBody.Position;
				float r3 = d2.LengthSquared();
				if (!(r3 <= 1.1920929E-07f) && !(r3 > MaxRadius * MaxRadius) && !(r3 < MinRadius * MinRadius))
				{
					switch (GravityType)
					{
					case GravityType.DistanceSquared:
						f = Strength / r3 * worldBody.Mass * d2;
						break;
					case GravityType.Linear:
						f = Strength / Mathx.Sqrt(r3) * worldBody.Mass * d2;
						break;
					}
					worldBody.ApplyForce(ref f);
				}
			}
		}
	}

	public void AddBody(Body body)
	{
		Bodies.Add(body);
	}

	public void AddPoint(Vector2 point)
	{
		Points.Add(point);
	}
}
