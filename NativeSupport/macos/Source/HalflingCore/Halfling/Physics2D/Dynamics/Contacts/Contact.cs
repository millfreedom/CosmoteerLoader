using System;
using System.Numerics;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Dynamics.Contacts;

/// <summary>
/// The class manages contact between two shapes. A contact exists for each overlapping
/// AABB in the broad-phase (except if filtered). Therefore a contact object may exist
/// that has no contact points.
/// </summary>
public class Contact
{
	private enum ContactType
	{
		NotSupported,
		Polygon,
		PolygonAndCircle,
		Circle,
		EdgeAndPolygon,
		EdgeAndCircle,
		ChainAndPolygon,
		ChainAndCircle
	}

	private ContactType _type;

	private static EdgeShape _edge = new EdgeShape();

	private static ContactType[,] _registers = new ContactType[4, 4]
	{
		{
			ContactType.Circle,
			ContactType.EdgeAndCircle,
			ContactType.PolygonAndCircle,
			ContactType.ChainAndCircle
		},
		{
			ContactType.EdgeAndCircle,
			ContactType.NotSupported,
			ContactType.EdgeAndPolygon,
			ContactType.NotSupported
		},
		{
			ContactType.PolygonAndCircle,
			ContactType.EdgeAndPolygon,
			ContactType.Polygon,
			ContactType.ChainAndPolygon
		},
		{
			ContactType.ChainAndCircle,
			ContactType.NotSupported,
			ContactType.ChainAndPolygon,
			ContactType.NotSupported
		}
	};

	internal ContactEdge _nodeA = new ContactEdge();

	internal ContactEdge _nodeB = new ContactEdge();

	internal int _toiCount;

	internal float _toi;

	/// <summary>
	/// Get the contact manifold. Do not modify the manifold unless you understand the
	/// internals of Box2D.
	/// </summary>
	public Manifold Manifold;

	public Fixture FixtureA { get; internal set; }

	public Fixture FixtureB { get; internal set; }

	public float Friction { get; set; }

	public float Restitution { get; set; }

	/// Get or set the desired tangent speed for a conveyor belt behavior. In meters per second.
	public float TangentSpeed { get; set; }

	/// Enable/disable this contact. This can be used inside the pre-solve
	/// contact listener. The contact is only disabled for the current
	/// time step (or sub-step in continuous collisions).
	/// NOTE: If you are setting Enabled to a constant true or false,
	/// use the explicit Enable() or Disable() functions instead to
	/// save the CPU from doing a branch operation.
	public bool Enabled { get; set; }

	/// <summary>
	/// Get the child primitive index for fixture A.
	/// </summary>
	/// <value>The child index A.</value>
	public int ChildIndexA { get; internal set; }

	/// <summary>
	/// Get the child primitive index for fixture B.
	/// </summary>
	/// <value>The child index B.</value>
	public int ChildIndexB { get; internal set; }

	/// <summary>
	/// Get the next contact in the world's contact list.
	/// </summary>
	/// <value>The next.</value>
	public Contact Next { get; internal set; }

	/// <summary>
	/// Get the previous contact in the world's contact list.
	/// </summary>
	/// <value>The prev.</value>
	public Contact Prev { get; internal set; }

	/// <summary>
	/// Determines whether this contact is touching.
	/// </summary>
	/// <returns>
	/// 	<c>true</c> if this instance is touching; otherwise, <c>false</c>.
	/// </returns>
	public bool IsTouching { get; set; }

	internal bool IslandFlag { get; set; }

	internal bool TOIFlag { get; set; }

	internal bool FilterFlag { get; set; }

	public void ResetRestitution()
	{
		Restitution = Settings.MixRestitution(FixtureA.Restitution, FixtureB.Restitution);
	}

	public void ResetFriction()
	{
		Friction = Settings.MixFriction(FixtureA.Friction, FixtureB.Friction);
	}

	protected Contact(Fixture fA, int indexA, Fixture fB, int indexB)
	{
		Reset(fA, indexA, fB, indexB);
	}

	/// <summary>
	/// Gets the world manifold.
	/// </summary>
	public void GetWorldManifold(out Vector2 normal, out FixedArray2<Vector2> points)
	{
		Body bodyA = FixtureA.Body;
		Body bodyB = FixtureB.Body;
		Shape shapeA = FixtureA.Shape;
		Shape shapeB = FixtureB.Shape;
		ContactSolver.WorldManifold.Initialize(ref Manifold, ref bodyA._xf, shapeA.Radius, ref bodyB._xf, shapeB.Radius, out normal, out points);
	}

	private void Reset(Fixture fA, int indexA, Fixture fB, int indexB)
	{
		Enabled = true;
		IsTouching = false;
		IslandFlag = false;
		FilterFlag = false;
		TOIFlag = false;
		FixtureA = fA;
		FixtureB = fB;
		ChildIndexA = indexA;
		ChildIndexB = indexB;
		Manifold.PointCount = 0;
		Next = null;
		Prev = null;
		_nodeA.Contact = null;
		_nodeA.Other = null;
		_nodeA.Next = null;
		_nodeA.Prev = null;
		_nodeB.Contact = null;
		_nodeB.Other = null;
		_nodeB.Next = null;
		_nodeB.Prev = null;
		_toiCount = 0;
		if (FixtureA != null && FixtureB != null)
		{
			Friction = Settings.MixFriction(FixtureA.Friction, FixtureB.Friction);
			Restitution = Settings.MixRestitution(FixtureA.Restitution, FixtureB.Restitution);
		}
		TangentSpeed = 0f;
	}

	/// <summary>
	/// Update the contact manifold and touching status.
	/// Note: do not assume the fixture AABBs are overlapping or are valid.
	/// </summary>
	/// <param name="contactManager">The contact manager.</param>
	internal void Update(ContactManager contactManager)
	{
		Body bodyA = FixtureA.Body;
		Body bodyB = FixtureB.Body;
		if (FixtureA == null || FixtureB == null)
		{
			return;
		}
		Manifold oldManifold = Manifold;
		Enabled = true;
		bool wasTouching = IsTouching;
		bool sensor = FixtureA.IsSensor || FixtureB.IsSensor;
		bool touching;
		if (sensor)
		{
			Shape shapeA = FixtureA.Shape;
			Shape shapeB = FixtureB.Shape;
			touching = Halfling.Physics2D.Collision.Collision.TestOverlap(shapeA, ChildIndexA, shapeB, ChildIndexB, ref bodyA._xf, ref bodyB._xf);
			Manifold.PointCount = 0;
		}
		else
		{
			Evaluate(ref Manifold, ref bodyA._xf, ref bodyB._xf);
			touching = Manifold.PointCount > 0;
			for (int i = 0; i < Manifold.PointCount; i++)
			{
				ManifoldPoint mp2 = Manifold.Points[i];
				mp2.NormalImpulse = 0f;
				mp2.TangentImpulse = 0f;
				ContactID id2 = mp2.Id;
				for (int j = 0; j < oldManifold.PointCount; j++)
				{
					ManifoldPoint mp3 = oldManifold.Points[j];
					if (mp3.Id.Key == id2.Key)
					{
						mp2.NormalImpulse = mp3.NormalImpulse;
						mp2.TangentImpulse = mp3.TangentImpulse;
						break;
					}
				}
				Manifold.Points[i] = mp2;
			}
			if (touching != wasTouching)
			{
				bodyA.Awake = true;
				bodyB.Awake = true;
			}
		}
		IsTouching = touching;
		if (!wasTouching)
		{
			if (touching)
			{
				bool enabledA = true;
				bool enabledB = true;
				if (FixtureA.OnCollision != null)
				{
					Delegate[] invocationList = FixtureA.OnCollision.GetInvocationList();
					for (int k = 0; k < invocationList.Length; k++)
					{
						OnCollisionEventHandler handler = (OnCollisionEventHandler)invocationList[k];
						enabledA = handler(FixtureA, FixtureB, this) & enabledA;
					}
				}
				if (FixtureB?.OnCollision != null)
				{
					Delegate[] invocationList2 = FixtureB.OnCollision.GetInvocationList();
					for (int l = 0; l < invocationList2.Length; l++)
					{
						OnCollisionEventHandler handler2 = (OnCollisionEventHandler)invocationList2[l];
						enabledB = handler2(FixtureB, FixtureA, this) & enabledB;
					}
				}
				if (FixtureA?.Body != null && FixtureA.Body.onCollisionEventHandler != null)
				{
					Delegate[] invocationList3 = FixtureA.Body.onCollisionEventHandler.GetInvocationList();
					for (int m = 0; m < invocationList3.Length; m++)
					{
						OnCollisionEventHandler handler3 = (OnCollisionEventHandler)invocationList3[m];
						enabledA = handler3(FixtureA, FixtureB, this) & enabledA;
					}
				}
				if (FixtureB?.Body != null && FixtureB.Body.onCollisionEventHandler != null)
				{
					Delegate[] invocationList4 = FixtureB.Body.onCollisionEventHandler.GetInvocationList();
					for (int n = 0; n < invocationList4.Length; n++)
					{
						OnCollisionEventHandler handler4 = (OnCollisionEventHandler)invocationList4[n];
						enabledB = handler4(FixtureB, FixtureA, this) & enabledB;
					}
				}
				Enabled = enabledA & enabledB;
				if ((enabledA & enabledB) && contactManager.BeginContact != null)
				{
					Enabled = contactManager.BeginContact(this);
				}
				if (!Enabled)
				{
					IsTouching = false;
				}
			}
		}
		else if (!touching)
		{
			if (FixtureA != null && FixtureA.OnSeparation != null)
			{
				FixtureA.OnSeparation(FixtureA, FixtureB, this);
			}
			if (FixtureB != null && FixtureB.OnSeparation != null)
			{
				FixtureB.OnSeparation(FixtureB, FixtureA, this);
			}
			if (FixtureA != null && FixtureA.Body != null && FixtureA.Body.onSeparationEventHandler != null)
			{
				FixtureA.Body.onSeparationEventHandler(FixtureA, FixtureB, this);
			}
			if (FixtureB != null && FixtureB.Body != null && FixtureB.Body.onSeparationEventHandler != null)
			{
				FixtureB.Body.onSeparationEventHandler(FixtureB, FixtureA, this);
			}
			if (contactManager.EndContact != null)
			{
				contactManager.EndContact(this);
			}
		}
		if (!sensor && contactManager.PreSolve != null)
		{
			contactManager.PreSolve(this, ref oldManifold);
		}
	}

	/// <summary>
	/// Evaluate this contact with your own manifold and transforms.
	/// </summary>
	/// <param name="manifold">The manifold.</param>
	/// <param name="transformA">The first transform.</param>
	/// <param name="transformB">The second transform.</param>
	private void Evaluate(ref Manifold manifold, ref Transform transformA, ref Transform transformB)
	{
		switch (_type)
		{
		case ContactType.Polygon:
			Halfling.Physics2D.Collision.Collision.CollidePolygons(ref manifold, (PolygonShape)FixtureA.Shape, ref transformA, (PolygonShape)FixtureB.Shape, ref transformB);
			break;
		case ContactType.PolygonAndCircle:
			Halfling.Physics2D.Collision.Collision.CollidePolygonAndCircle(ref manifold, (PolygonShape)FixtureA.Shape, ref transformA, (CircleShape)FixtureB.Shape, ref transformB);
			break;
		case ContactType.EdgeAndCircle:
			Halfling.Physics2D.Collision.Collision.CollideEdgeAndCircle(ref manifold, (EdgeShape)FixtureA.Shape, ref transformA, (CircleShape)FixtureB.Shape, ref transformB);
			break;
		case ContactType.EdgeAndPolygon:
			Halfling.Physics2D.Collision.Collision.CollideEdgeAndPolygon(ref manifold, (EdgeShape)FixtureA.Shape, ref transformA, (PolygonShape)FixtureB.Shape, ref transformB);
			break;
		case ContactType.ChainAndCircle:
		{
			ChainShape chain = (ChainShape)FixtureA.Shape;
			chain.GetChildEdge(_edge, ChildIndexA);
			Halfling.Physics2D.Collision.Collision.CollideEdgeAndCircle(ref manifold, _edge, ref transformA, (CircleShape)FixtureB.Shape, ref transformB);
			break;
		}
		case ContactType.ChainAndPolygon:
		{
			ChainShape loop2 = (ChainShape)FixtureA.Shape;
			loop2.GetChildEdge(_edge, ChildIndexA);
			Halfling.Physics2D.Collision.Collision.CollideEdgeAndPolygon(ref manifold, _edge, ref transformA, (PolygonShape)FixtureB.Shape, ref transformB);
			break;
		}
		case ContactType.Circle:
			Halfling.Physics2D.Collision.Collision.CollideCircles(ref manifold, (CircleShape)FixtureA.Shape, ref transformA, (CircleShape)FixtureB.Shape, ref transformB);
			break;
		}
	}

	internal static Contact Create(ContactManager contactManager, Fixture fixtureA, int indexA, Fixture fixtureB, int indexB)
	{
		ShapeType type1 = fixtureA.Shape.ShapeType;
		ShapeType type2 = fixtureB.Shape.ShapeType;
		Contact c = null;
		ContactListHead contactPoolList = contactManager._contactPoolList;
		if (contactPoolList.Next != contactPoolList)
		{
			c = contactPoolList.Next;
			contactPoolList.Next = c.Next;
			c.Next = null;
		}
		if ((type1 >= type2 || (type1 == ShapeType.Edge && type2 == ShapeType.Polygon)) && (type2 != ShapeType.Edge || type1 != ShapeType.Polygon))
		{
			if (c == null)
			{
				c = new Contact(fixtureA, indexA, fixtureB, indexB);
			}
			else
			{
				c.Reset(fixtureA, indexA, fixtureB, indexB);
			}
		}
		else if (c == null)
		{
			c = new Contact(fixtureB, indexB, fixtureA, indexA);
		}
		else
		{
			c.Reset(fixtureB, indexB, fixtureA, indexA);
		}
		c._type = _registers[(int)type1, (int)type2];
		return c;
	}

	internal void Destroy()
	{
		if (Manifold.PointCount > 0 && !FixtureA.IsSensor && !FixtureB.IsSensor)
		{
			FixtureA.Body.Awake = true;
			FixtureB.Body.Awake = true;
		}
		Reset(null, 0, null, 0);
	}
}
