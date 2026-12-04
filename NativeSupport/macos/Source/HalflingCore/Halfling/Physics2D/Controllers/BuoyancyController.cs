using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Controllers;

public sealed class BuoyancyController : Controller
{
	/// <summary>
	/// Controls the rotational drag that the fluid exerts on the bodies within it. Use higher values will simulate thick fluid, like honey, lower values to
	/// simulate water-like fluids.
	/// </summary>
	public float AngularDragCoefficient;

	/// <summary>
	/// Density of the fluid. Higher values will make things more buoyant, lower values will cause things to sink.
	/// </summary>
	public float Density;

	/// <summary>
	/// Controls the linear drag that the fluid exerts on the bodies within it.  Use higher values will simulate thick fluid, like honey, lower values to
	/// simulate water-like fluids.
	/// </summary>
	public float LinearDragCoefficient;

	/// <summary>
	/// Acts like waterflow. Defaults to 0,0.
	/// </summary>
	public Vector2 Velocity;

	private AABB _container;

	private Vector2 _gravity;

	private Vector2 _normal;

	private float _offset;

	private ICollection<Body> _uniqueBodies = new List<Body>();

	public AABB Container
	{
		get
		{
			return _container;
		}
		set
		{
			_container = value;
			_offset = _container.UpperBound.Y;
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Controllers.BuoyancyController" /> class.
	/// </summary>
	/// <param name="container">Only bodies inside this AABB will be influenced by the controller</param>
	/// <param name="density">Density of the fluid</param>
	/// <param name="linearDragCoefficient">Linear drag coefficient of the fluid</param>
	/// <param name="rotationalDragCoefficient">Rotational drag coefficient of the fluid</param>
	/// <param name="gravity">The direction gravity acts. Buoyancy force will act in opposite direction of gravity.</param>
	public BuoyancyController(AABB container, float density, float linearDragCoefficient, float rotationalDragCoefficient, Vector2 gravity)
	{
		Container = container;
		_normal = new Vector2(0f, 1f);
		Density = density;
		LinearDragCoefficient = linearDragCoefficient;
		AngularDragCoefficient = rotationalDragCoefficient;
		_gravity = gravity;
	}

	public override void Update(float dt)
	{
		_uniqueBodies.Clear();
		World.QueryAABB((Fixture fixture2) =>
		{
			if (fixture2.Body.BodyType == BodyType.Static || !fixture2.Body.Awake)
			{
				return true;
			}
			if (!_uniqueBodies.Contains(fixture2.Body))
			{
				_uniqueBodies.Add(fixture2.Body);
			}
			return true;
		}, ref _container);
		foreach (Body body in _uniqueBodies)
		{
			Vector2 areac = Vector2.Zero;
			Vector2 massc = Vector2.Zero;
			float area = 0f;
			float mass = 0f;
			for (int j = 0; j < body.FixtureList.Count; j++)
			{
				Fixture fixture = body.FixtureList[j];
				if (fixture.Shape.ShapeType == ShapeType.Polygon || fixture.Shape.ShapeType == ShapeType.Circle)
				{
					Shape shape = fixture.Shape;
					float sarea = shape.ComputeSubmergedArea(ref _normal, _offset, ref body._xf, out var sc);
					area += sarea;
					areac.X += sarea * sc.X;
					areac.Y += sarea * sc.Y;
					mass += sarea * shape.Density;
					massc.X += sarea * sc.X * shape.Density;
					massc.Y += sarea * sc.Y * shape.Density;
				}
			}
			areac.X /= area;
			areac.Y /= area;
			massc.X /= mass;
			massc.Y /= mass;
			if (!(area < 1.1920929E-07f))
			{
				Vector2 buoyancyForce = (0f - Density) * area * _gravity;
				body.ApplyForce(buoyancyForce, massc);
				Vector2 dragForce = body.GetLinearVelocityFromWorldPoint(areac) - Velocity;
				dragForce *= (0f - LinearDragCoefficient) * area;
				body.ApplyForce(dragForce, areac);
				body.ApplyTorque((0f - body.Inertia) / body.Mass * area * body.AngularVelocity * AngularDragCoefficient);
			}
		}
	}
}
