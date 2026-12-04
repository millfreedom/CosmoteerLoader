using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common.Decomposition;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Common.PhysicsLogic;

/// <summary>
/// A type of body that supports multiple fixtures that can break apart.
/// </summary>
public class BreakableBody
{
	public enum BreakableBodyState
	{
		Unbroken,
		ShouldBreak,
		Broken
	}

	private float[] _angularVelocitiesCache = new float[8];

	private Vector2[] _velocitiesCache = new Vector2[8];

	public List<Fixture> Parts = new List<Fixture>(8);

	/// <summary>
	/// The force needed to break the body apart.
	/// Default: 500
	/// </summary>
	public float Strength = 500f;

	public World World { get; private set; }

	public Body MainBody { get; private set; }

	public BreakableBodyState State { get; private set; }

	private BreakableBody(World world)
	{
		World = world;
		ContactManager contactManager = World.ContactManager;
		contactManager.PostSolve = (PostSolveDelegate)Delegate.Combine(contactManager.PostSolve, new PostSolveDelegate(PostSolve));
		State = BreakableBodyState.Unbroken;
	}

	public BreakableBody(World world, IEnumerable<Vertices> vertices, float density, Vector2 position = default(Vector2), float rotation = 0f)
		: this(world)
	{
		MainBody = World.CreateBody(position, rotation, BodyType.Dynamic);
		foreach (Vertices part in vertices)
		{
			PolygonShape polygonShape = new PolygonShape(part, density);
			Fixture fixture = MainBody.CreateFixture(polygonShape);
			Parts.Add(fixture);
		}
	}

	public BreakableBody(World world, IEnumerable<Shape> shapes, Vector2 position = default(Vector2), float rotation = 0f)
		: this(world)
	{
		MainBody = World.CreateBody(position, rotation, BodyType.Dynamic);
		foreach (Shape part in shapes)
		{
			Fixture fixture = MainBody.CreateFixture(part);
			Parts.Add(fixture);
		}
	}

	public BreakableBody(World world, Vertices vertices, float density, Vector2 position = default(Vector2), float rotation = 0f)
		: this(world)
	{
		MainBody = World.CreateBody(position, rotation, BodyType.Dynamic);
		List<Vertices> triangles = Triangulate.ConvexPartition(vertices, TriangulationAlgorithm.Earclip);
		foreach (Vertices part in triangles)
		{
			PolygonShape polygonShape = new PolygonShape(part, density);
			Fixture fixture = MainBody.CreateFixture(polygonShape);
			Parts.Add(fixture);
		}
	}

	private void PostSolve(Contact contact, ContactVelocityConstraint impulse)
	{
		if (State != BreakableBodyState.Broken && (Parts.Contains(contact.FixtureA) || Parts.Contains(contact.FixtureB)))
		{
			float maxImpulse = 0f;
			int count = contact.Manifold.PointCount;
			for (int i = 0; i < count; i++)
			{
				maxImpulse = Mathx.Max(maxImpulse, impulse.points[i].normalImpulse);
			}
			if (maxImpulse > Strength)
			{
				State = BreakableBodyState.ShouldBreak;
			}
		}
	}

	public void Update()
	{
		switch (State)
		{
		case BreakableBodyState.Unbroken:
			CacheVelocities();
			break;
		case BreakableBodyState.ShouldBreak:
			Decompose();
			break;
		}
	}

	private void CacheVelocities()
	{
		if (Parts.Count > _angularVelocitiesCache.Length)
		{
			_velocitiesCache = new Vector2[Parts.Count];
			_angularVelocitiesCache = new float[Parts.Count];
		}
		for (int i = 0; i < Parts.Count; i++)
		{
			_velocitiesCache[i] = Parts[i].Body.LinearVelocity;
			_angularVelocitiesCache[i] = Parts[i].Body.AngularVelocity;
		}
	}

	private void Decompose()
	{
		if (State == BreakableBodyState.Broken)
		{
			throw new InvalidOperationException("BreakableBody is allready broken");
		}
		ContactManager contactManager = World.ContactManager;
		contactManager.PostSolve = (PostSolveDelegate)Delegate.Remove(contactManager.PostSolve, new PostSolveDelegate(PostSolve));
		for (int i = 0; i < Parts.Count; i++)
		{
			Fixture oldFixture = Parts[i];
			Shape shape = oldFixture.Shape.Clone();
			object fixtureTag = oldFixture.UserData;
			MainBody.Remove(oldFixture);
			Body body = World.CreateBody(MainBody.Position, MainBody.Rotation, BodyType.Dynamic);
			body.UserData = MainBody.UserData;
			Fixture newFixture = body.CreateFixture(shape);
			newFixture.UserData = fixtureTag;
			Parts[i] = newFixture;
			body.AngularVelocity = _angularVelocitiesCache[i];
			body.LinearVelocity = _velocitiesCache[i];
		}
		World.Remove(MainBody);
		State = BreakableBodyState.Broken;
	}
}
