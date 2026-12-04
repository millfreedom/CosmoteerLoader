using System;
using System.Numerics;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

/// <summary>
/// A fixture is used to attach a Shape to a body for collision detection. A fixture
/// inherits its transform from its parent. Fixtures hold additional non-geometric data
/// such as friction, collision filters, etc.
/// Fixtures are created via Body.CreateFixture.
/// Warning: You cannot reuse fixtures.
/// </summary>
public class Fixture
{
	internal Category _collidesWith;

	internal Category _collisionCategories;

	internal short _collisionGroup;

	/// <summary>
	/// Fires when two shapes collide and a contact is created between them.
	/// Note that the first fixture argument is always the fixture that the delegate is subscribed to.
	/// </summary>
	public OnCollisionEventHandler? OnCollision;

	/// <summary>
	/// Fires when two shapes separate and a contact is removed between them.
	/// Note: This can in some cases be called multiple times, as a fixture can have multiple contacts.
	/// Note The first fixture argument is always the fixture that the delegate is subscribed to.
	/// </summary>
	public OnSeparationEventHandler? OnSeparation;

	/// <summary>
	/// Set the user data. Use this to store your application specific data.
	/// </summary>
	/// <value>The user data.</value>
	public object? UserData;

	public BodyFixtureProxy[] Proxies { get; private set; }

	public int ProxyCount { get; private set; }

	/// <summary>
	/// Defaults to 0
	///
	/// Collision groups allow a certain group of objects to never collide (negative)
	/// or always collide (positive). Zero means no collision group. Non-zero group
	/// filtering always wins against the mask bits.
	/// </summary>
	public short CollisionGroup
	{
		get
		{
			return _collisionGroup;
		}
		set
		{
			if (_collisionGroup != value)
			{
				_collisionGroup = value;
				Refilter();
			}
		}
	}

	/// <summary>
	/// Defaults to Category.All
	///
	/// The collision mask bits. This states the categories that this
	/// fixture would accept for collision.
	/// </summary>
	public Category CollidesWith
	{
		get
		{
			return _collidesWith;
		}
		set
		{
			if (_collidesWith != value)
			{
				_collidesWith = value;
				UpdateProxyCollidesWith();
				Refilter();
			}
		}
	}

	/// <summary>
	/// The collision categories this fixture is a part of.
	///
	/// Defaults to Category.Cat1
	/// </summary>
	public Category CollisionCategories
	{
		get
		{
			return _collisionCategories;
		}
		set
		{
			if (_collisionCategories != value)
			{
				_collisionCategories = value;
				UpdateProxyCategories();
				Refilter();
			}
		}
	}

	/// <summary>
	/// Get the child Shape.
	/// </summary>
	/// <value>The shape.</value>
	public Shape Shape { get; private set; }

	/// <summary>
	/// Gets or sets a value indicating whether this fixture is a sensor.
	/// </summary>
	/// <value><c>true</c> if this instance is a sensor; otherwise, <c>false</c>.</value>
	public bool IsSensor
	{
		get
		{
			return field;
		}
		set
		{
			if (Body != null)
			{
				Body.Awake = true;
			}
			field = value;
		}
	}

	/// <summary>
	/// Get the parent body of this fixture. This is null if the fixture is not attached.
	/// </summary>
	/// <value>The body.</value>
	public Body? Body { get; internal set; }

	/// <summary>
	/// Set the coefficient of friction. This will _not_ change the friction of
	/// existing contacts.
	/// </summary>
	/// <value>The friction.</value>
	public float Friction
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// Set the coefficient of restitution. This will not change the restitution of
	/// existing contacts.
	/// </summary>
	/// <value>The restitution.</value>
	public float Restitution
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	internal Fixture()
	{
		_collisionCategories = Category.Cat1;
		_collidesWith = Category.All;
		_collisionGroup = 0;
		Friction = 0.2f;
		Restitution = 0f;
	}

	public Fixture(Shape shape)
		: this()
	{
		Shape = shape.Clone();
		Proxies = new BodyFixtureProxy[Shape.ChildCount];
		ProxyCount = 0;
	}

	/// <summary>
	/// Contacts are persistant and will keep being persistant unless they are
	/// flagged for filtering.
	/// This methods flags all contacts associated with the body for filtering.
	/// </summary>
	private void Refilter()
	{
		if (Body?.World == null)
		{
			return;
		}
		for (ContactEdge edge = Body.ContactList; edge != null; edge = edge.Next)
		{
			Contact contact = edge.Contact;
			Fixture fixtureA = contact.FixtureA;
			Fixture fixtureB = contact.FixtureB;
			if (fixtureA == this || fixtureB == this)
			{
				contact.FilterFlag = true;
			}
		}
		if (!Body.UseWholeBodyBroadPhase)
		{
			IBroadPhase<BodyFixtureProxy> broadPhase = Body.World.ContactManager.BroadPhase;
			TouchProxies(broadPhase);
		}
	}

	/// <summary>
	/// Touch each proxy so that new pairs may be created
	/// </summary>
	/// <param name="broadPhase"></param>
	internal void TouchProxies(IBroadPhase<BodyFixtureProxy> broadPhase)
	{
		for (int i = 0; i < ProxyCount; i++)
		{
			broadPhase.TouchProxy(Proxies[i].ProxyId);
		}
	}

	private void UpdateProxyCategories()
	{
		if (Body == null)
		{
			return;
		}
		if (Body.UseWholeBodyBroadPhase)
		{
			for (int i = 0; i < ProxyCount; i++)
			{
				Body.FixtureTree.SetCategories(Proxies[i].ProxyId, CollisionCategories);
			}
			if (Body.World != null)
			{
				Body.World.ContactManager.BroadPhase.SetCategories(Body._proxyId, Body.FixtureTree.RootCategories);
			}
		}
		else if (Body.World != null)
		{
			IBroadPhase<BodyFixtureProxy> broadPhase = Body.World.ContactManager.BroadPhase;
			for (int j = 0; j < ProxyCount; j++)
			{
				broadPhase.SetCategories(Proxies[j].ProxyId, CollisionCategories);
			}
		}
	}

	private void UpdateProxyCollidesWith()
	{
		if (Body == null)
		{
			return;
		}
		if (Body.UseWholeBodyBroadPhase)
		{
			for (int i = 0; i < ProxyCount; i++)
			{
				Body.FixtureTree.SetCollidesWith(Proxies[i].ProxyId, CollidesWith);
			}
			if (Body.World != null)
			{
				Body.World.ContactManager.BroadPhase.SetCollidesWith(Body._proxyId, Body.FixtureTree.RootCollidesWith);
			}
		}
		else if (Body.World != null)
		{
			IBroadPhase<BodyFixtureProxy> broadPhase = Body.World.ContactManager.BroadPhase;
			for (int j = 0; j < ProxyCount; j++)
			{
				broadPhase.SetCollidesWith(Proxies[j].ProxyId, CollidesWith);
			}
		}
	}

	/// <summary>
	/// Test a point for containment in this fixture.
	/// </summary>
	/// <param name="point">A point in world coordinates.</param>
	/// <returns></returns>
	public bool TestPoint(ref Vector2 point)
	{
		return Shape.TestPoint(ref Body._xf, ref point);
	}

	/// <summary>
	/// Cast a ray against this Shape.
	/// </summary>
	/// <param name="output">The ray-cast results.</param>
	/// <param name="input">The ray-cast input parameters.</param>
	/// <param name="childIndex">Index of the child.</param>
	/// <returns></returns>
	public bool RayCast(out RayCastOutput output, ref RayCastInput input, int childIndex)
	{
		return Shape.RayCast(out output, ref input, ref Body._xf, childIndex);
	}

	/// <summary>
	/// Get the fixture's AABB. This AABB may be enlarge and/or stale.
	/// If you need a more accurate AABB, compute it using the Shape and
	/// the body transform.
	/// </summary>
	/// <param name="aabb">The aabb.</param>
	/// <param name="childIndex">Index of the child.</param>
	public void GetAABB(out AABB aabb, int childIndex)
	{
		aabb = Proxies[childIndex].AABB;
	}

	internal void CreateProxies(DynamicTree<BodyFixtureProxy> fixtureTree, ref Transform xf)
	{
		if (ProxyCount != 0)
		{
			throw new InvalidOperationException("Proxies already created for this Fixture.");
		}
		ProxyCount = Shape.ChildCount;
		for (int i = 0; i < ProxyCount; i++)
		{
			BodyFixtureProxy proxy = new BodyFixtureProxy
			{
				Body = Body,
				Fixture = this,
				ChildIndex = i
			};
			Shape.ComputeAABB(out proxy.AABB, ref xf, i);
			proxy.ProxyId = fixtureTree.AddProxy(ref proxy.AABB, CollisionCategories, CollidesWith);
			fixtureTree.SetUserData(proxy.ProxyId, proxy);
			Proxies[i] = proxy;
		}
	}

	internal void CreateProxies(IBroadPhase<BodyFixtureProxy> broadPhase, ref Transform xf)
	{
		if (ProxyCount != 0)
		{
			throw new InvalidOperationException("Proxies already created for this Fixture.");
		}
		ProxyCount = Shape.ChildCount;
		for (int i = 0; i < ProxyCount; i++)
		{
			BodyFixtureProxy proxy = new BodyFixtureProxy
			{
				Body = Body,
				Fixture = this,
				ChildIndex = i
			};
			Shape.ComputeAABB(out proxy.AABB, ref xf, i);
			proxy.ProxyId = broadPhase.AddProxy(ref proxy.AABB, CollisionCategories, CollidesWith);
			broadPhase.SetProxy(proxy.ProxyId, ref proxy);
			Proxies[i] = proxy;
		}
	}

	internal void DestroyProxies(DynamicTree<BodyFixtureProxy> fixtureTree)
	{
		for (int i = 0; i < ProxyCount; i++)
		{
			fixtureTree.RemoveProxy(Proxies[i].ProxyId);
			Proxies[i].ProxyId = -1;
		}
		ProxyCount = 0;
	}

	internal void DestroyProxies(IBroadPhase<BodyFixtureProxy> broadPhase)
	{
		for (int i = 0; i < ProxyCount; i++)
		{
			broadPhase.RemoveProxy(Proxies[i].ProxyId);
			Proxies[i].ProxyId = -1;
		}
		ProxyCount = 0;
	}

	internal void Synchronize(IBroadPhase<BodyFixtureProxy> broadPhase, ref Transform transform1, ref Transform transform2)
	{
		for (int i = 0; i < ProxyCount; i++)
		{
			BodyFixtureProxy proxy = Proxies[i];
			Shape.ComputeAABB(out var aabb1, ref transform1, proxy.ChildIndex);
			Shape.ComputeAABB(out var aabb2, ref transform2, proxy.ChildIndex);
			proxy.AABB.Combine(ref aabb1, ref aabb2);
			Vector2 displacement = transform2.p - transform1.p;
			broadPhase.MoveProxy(proxy.ProxyId, ref proxy.AABB, displacement);
		}
	}

	/// <summary>
	/// Clones the fixture onto the specified body.
	/// </summary>
	/// <param name="body">The body you wish to clone the fixture onto.</param>
	/// <returns>The cloned fixture.</returns>
	public Fixture CloneOnto(Body body)
	{
		return CloneOnto(body, Shape);
	}

	/// <summary>
	/// Clones the fixture and attached shape onto the specified body.
	/// Note: This is used only by Deserialization.
	/// </summary>
	/// <param name="body">The body you wish to clone the fixture onto.</param>
	/// <returns>The cloned fixture.</returns>
	internal Fixture CloneOnto(Body body, Shape shape)
	{
		Fixture fixture = new Fixture(shape.Clone());
		fixture.UserData = UserData;
		fixture.Restitution = Restitution;
		fixture.Friction = Friction;
		fixture.IsSensor = IsSensor;
		fixture._collisionGroup = _collisionGroup;
		fixture._collisionCategories = _collisionCategories;
		fixture._collidesWith = _collidesWith;
		body.Add(fixture);
		return fixture;
	}
}
