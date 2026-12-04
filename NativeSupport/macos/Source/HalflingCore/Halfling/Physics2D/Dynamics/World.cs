using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using System.Threading;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Decomposition;
using Halfling.Physics2D.Common.Maths;
using Halfling.Physics2D.Controllers;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Physics2D.Dynamics.Joints;
using Halfling.Physics2D.Fluids;

namespace Halfling.Physics2D.Dynamics;

/// <summary>
/// The world class manages all physics entities, dynamic simulation,
/// and asynchronous queries.
/// </summary>
public class World
{
	/// <summary>This is only for debugging the solver</summary>
	private const bool _warmStarting = true;

	/// <summary>This is only for debugging the solver</summary>
	private const bool _subStepping = false;

	private bool _stepComplete = true;

	private float _invDt0;

	private Body[] _stack = new Body[64];

	private List<Body> _bodyAddList = new List<Body>();

	private List<Body> _bodyRemoveList = new List<Body>();

	private List<Joint> _jointAddList = new List<Joint>();

	private List<Joint> _jointRemoveList = new List<Joint>();

	private readonly ThreadLocal<Func<Fixture, bool>> _queryAABBCallback = new ThreadLocal<Func<Fixture, bool>>();

	private Func<AABB, Category, int, object, bool> _queryAABBCallbackBroadPhaseWrapper;

	private Func<AABB, Category, int, object, bool> _queryAABBCallbackFixturePhaseWrapper;

	private TOIInput _input = new TOIInput();

	private readonly ThreadLocal<Fixture> _myFixture = new ThreadLocal<Fixture>();

	private readonly ThreadLocal<Vector2> _point1 = new ThreadLocal<Vector2>();

	private readonly ThreadLocal<Vector2> _point2 = new ThreadLocal<Vector2>();

	private readonly ThreadLocal<List<Fixture>> _testPointAllFixtures = new ThreadLocal<List<Fixture>>();

	private Stopwatch _watch = new Stopwatch();

	private readonly ThreadLocal<Func<Fixture, Vector2, Vector2, float, float>> _rayCastCallback = new ThreadLocal<Func<Fixture, Vector2, Vector2, float, float>>();

	private Func<RayCastInput, Category, int, object, float> _rayCastCallbackBroadPhaseWrapper;

	private Func<RayCastInput, Category, int, object, float> _rayCastCallbackFixturePhaseWrapper;

	internal bool _worldHasNewFixture;

	/// <summary>
	/// Set the user data. Use this to store your application specific data.
	/// </summary>
	/// <value>The user data.</value>
	public object UserData;

	/// <summary>
	/// Fires whenever a body has been added
	/// </summary>
	public BodyDelegate BodyAdded;

	/// <summary>
	/// Fires whenever a body has been removed
	/// </summary>
	public BodyDelegate BodyRemoved;

	/// <summary>
	/// Fires whenever a fixture has been added
	/// </summary>
	public FixtureDelegate FixtureAdded;

	/// <summary>
	/// Fires whenever a fixture has been removed
	/// </summary>
	public FixtureDelegate FixtureRemoved;

	/// <summary>
	/// Fires whenever a joint has been added
	/// </summary>
	public JointDelegate JointAdded;

	/// <summary>
	/// Fires whenever a joint has been removed
	/// </summary>
	public JointDelegate JointRemoved;

	/// <summary>
	/// Fires every time a controller is added to the World.
	/// </summary>
	public ControllerDelegate ControllerAdded;

	/// <summary>
	/// Fires every time a controlelr is removed form the World.
	/// </summary>
	public ControllerDelegate ControllerRemoved;

	public readonly List<Controller> ControllerList;

	/// <summary>
	/// Change the global gravity vector.
	/// </summary>
	/// <value>The gravity.</value>
	public Vector2 Gravity;

	/// <summary>
	/// Get the contact manager for testing.
	/// </summary>
	/// <value>The contact manager.</value>
	public readonly ContactManager ContactManager;

	/// <summary>
	/// Get the world body list.
	/// </summary>
	/// <value>The head of the world body list.</value>
	public readonly List<Body> BodyList;

	/// <summary>
	/// Get the world joint list.
	/// </summary>
	/// <value>The joint list.</value>
	public readonly List<Joint> JointList;

	public FluidSystem2 Fluid { get; private set; }

	/// <summary>
	/// Gets or sets the thread that will be used for thread assertions.
	/// </summary>
	public Thread PhysicsThread { get; set; } = Thread.CurrentThread;

	public TimeSpan UpdateTime { get; private set; }

	public TimeSpan ContinuousPhysicsTime { get; private set; }

	public TimeSpan ControllersUpdateTime { get; private set; }

	public TimeSpan AddRemoveTime { get; private set; }

	public TimeSpan NewContactsTime { get; private set; }

	public TimeSpan ContactsUpdateTime { get; private set; }

	public TimeSpan SolveUpdateTime { get; private set; }

	/// <summary>
	/// Get the number of broad-phase proxies.
	/// </summary>
	/// <value>The proxy count.</value>
	public int ProxyCount => ContactManager.BroadPhase.ProxyCount;

	/// <summary>
	/// Get the number of contacts (each may have 0 or more contact points).
	/// </summary>
	/// <value>The contact count.</value>
	public int ContactCount => ContactManager.ContactCount;

	/// <summary>
	/// Is the world locked (in the middle of a time step).
	/// </summary>
	public bool IsLocked { get; private set; }

	/// <summary>
	/// Is the world running (in the middle of a time step).
	/// </summary>
	/// <remarks>Deprecated in version 1.3</remarks>
	[Obsolete("Use IsLocked")]
	public bool IsStepping => IsLocked;

	/// <summary>
	/// Get the world contact list.
	/// ContactList is the head of a circular linked list. Use Contact.Next to get
	/// the next contact in the world list. A contact equal to ContactList indicates the end of the list.
	/// </summary>
	/// <value>The head of the world contact list.</value>
	/// <example>for (Contact c = World.ContactList.Next; c != World..ContactList; c = c.Next)</example>
	public ContactListHead ContactList => ContactManager.ContactList;

	/// <summary>
	/// If false, the whole simulation stops. It still processes added and removed geometries.
	/// </summary>
	public bool Enabled { get; set; }

	public Island Island { get; private set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Dynamics.World" /> class.
	/// </summary>
	public World()
	{
		Island = new Island();
		Enabled = true;
		ControllerList = new List<Controller>();
		BodyList = new List<Body>(32);
		JointList = new List<Joint>(32);
		_queryAABBCallbackBroadPhaseWrapper = QueryAABBCallbackBroadPhaseWrapper;
		_queryAABBCallbackFixturePhaseWrapper = QueryAABBCallbackFixturePhaseWrapper;
		_rayCastCallbackBroadPhaseWrapper = RayCastCallbackBroadPhaseWrapper;
		_rayCastCallbackFixturePhaseWrapper = RayCastCallbackFixturePhaseWrapper;
		Fluid = new FluidSystem2(new Vector2(0f, -1f), 5000, 150, 150);
		ContactManager = new ContactManager(new DynamicTreeBroadPhase<BodyFixtureProxy>());
		Gravity = new Vector2(0f, -9.80665f);
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Dynamics.World" /> class.
	/// </summary>
	/// <param name="gravity">The gravity.</param>
	public World(Vector2 gravity)
		: this()
	{
		Gravity = gravity;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Dynamics.World" /> class.
	/// </summary>
	[Obsolete("Use: new World(new QuadTreeBroadPhase(span));")]
	public World(AABB span)
		: this(new QuadTreeBroadPhase<BodyFixtureProxy>(span))
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Dynamics.World" /> class.
	/// </summary>
	public World(IBroadPhase<BodyFixtureProxy> broadPhase)
		: this()
	{
		ContactManager = new ContactManager(broadPhase);
	}

	private bool QueryAABBCallbackBroadPhaseWrapper(AABB aabb, Category categories, int proxyId, object userData)
	{
		BodyFixtureProxy proxy = ContactManager.BroadPhase.GetProxy(proxyId);
		if (proxy.Fixture != null)
		{
			return _queryAABBCallback.Value(proxy.Fixture);
		}
		Body body = proxy.Body;
		AABB.InvTransform(ref body._xf, ref aabb);
		body.FixtureTree.Query(_queryAABBCallbackFixturePhaseWrapper, ref aabb, categories, Category.All, out var proceeded, body);
		return proceeded;
	}

	private bool QueryAABBCallbackFixturePhaseWrapper(AABB aabb, Category categories, int proxyId, object userData)
	{
		Body body = (Body)userData;
		BodyFixtureProxy proxy = body.FixtureTree.GetUserData(proxyId);
		return _queryAABBCallback.Value(proxy.Fixture);
	}

	private float RayCastCallbackBroadPhaseWrapper(RayCastInput rayCastInput, Category categories, int proxyId, object userData)
	{
		BodyFixtureProxy proxy = ContactManager.BroadPhase.GetProxy(proxyId);
		if (proxy.Fixture != null)
		{
			Fixture fixture = proxy.Fixture;
			int index = proxy.ChildIndex;
			if (fixture.RayCast(out var output, ref rayCastInput, index))
			{
				float fraction = output.Fraction;
				Vector2 point = (1f - fraction) * rayCastInput.Point1 + fraction * rayCastInput.Point2;
				return _rayCastCallback.Value(fixture, point, output.Normal, fraction);
			}
			return rayCastInput.MaxFraction;
		}
		Body body = proxy.Body;
		rayCastInput.Point1 = Transform.Divide(rayCastInput.Point1, ref body._xf);
		rayCastInput.Point2 = Transform.Divide(rayCastInput.Point2, ref body._xf);
		body.FixtureTree.RayCast(_rayCastCallbackFixturePhaseWrapper, ref rayCastInput, categories, out var maxFraction, body);
		return maxFraction;
	}

	private float RayCastCallbackFixturePhaseWrapper(RayCastInput rayCastInput, Category category, int proxyId, object userData)
	{
		Body body = (Body)userData;
		BodyFixtureProxy proxy = body.FixtureTree.GetUserData(proxyId);
		Fixture fixture = proxy.Fixture;
		int index = proxy.ChildIndex;
		Transform t = Transform.Identity;
		if (fixture.Shape.RayCast(out var output, ref rayCastInput, ref t, index))
		{
			float fraction = output.Fraction;
			Vector2 point = (1f - fraction) * rayCastInput.Point1 + fraction * rayCastInput.Point2;
			point = Transform.Multiply(point, ref body._xf);
			Vector2 normal = Complex.Multiply(output.Normal, ref body._xf.q);
			return _rayCastCallback.Value(fixture, point, normal, fraction);
		}
		return rayCastInput.MaxFraction;
	}

	private void Solve(ref TimeStep step)
	{
		Island.Reset(BodyList.Count, ContactManager.ContactCount, JointList.Count, ContactManager);
		foreach (Body b in BodyList)
		{
			b._island = false;
		}
		for (Contact c = ContactManager.ContactList.Next; c != ContactManager.ContactList; c = c.Next)
		{
			c.IslandFlag = false;
		}
		foreach (Joint j in JointList)
		{
			j.IslandFlag = false;
		}
		int stackSize = BodyList.Count;
		if (stackSize > _stack.Length)
		{
			_stack = new Body[Mathx.Max(_stack.Length * 2, stackSize)];
		}
		else
		{
			Array.Clear(_stack, 0, _stack.Length);
		}
		for (int index = BodyList.Count - 1; index >= 0; index--)
		{
			Body seed = BodyList[index];
			if (!seed._island && seed.Awake && seed.Enabled && seed.BodyType != BodyType.Static)
			{
				Island.Clear();
				int stackCount = 0;
				_stack[stackCount++] = seed;
				seed._island = true;
				while (stackCount > 0)
				{
					Body b2 = _stack[--stackCount];
					Island.Add(b2);
					if (b2.BodyType == BodyType.Static)
					{
						continue;
					}
					for (ContactEdge ce = b2.ContactList; ce != null; ce = ce.Next)
					{
						Contact contact = ce.Contact;
						if (!contact.IslandFlag && ce.Contact.Enabled && ce.Contact.IsTouching)
						{
							bool sensorA = contact.FixtureA.IsSensor;
							bool sensorB = contact.FixtureB.IsSensor;
							if (!(sensorA | sensorB))
							{
								Island.Add(contact);
								contact.IslandFlag = true;
								Body other = ce.Other;
								if (!other._island)
								{
									_stack[stackCount++] = other;
									other._island = true;
								}
							}
						}
					}
					for (JointEdge je = b2.JointList; je != null; je = je.Next)
					{
						if (!je.Joint.IslandFlag)
						{
							Body other2 = je.Other;
							if (other2 != null)
							{
								if (other2.Enabled)
								{
									Island.Add(je.Joint);
									je.Joint.IslandFlag = true;
									if (!other2._island)
									{
										_stack[stackCount++] = other2;
										other2._island = true;
									}
								}
							}
							else
							{
								Island.Add(je.Joint);
								je.Joint.IslandFlag = true;
							}
						}
					}
				}
				Island.Solve(ref step, ref Gravity);
				for (int i = 0; i < Island.BodyCount; i++)
				{
					Body b3 = Island.Bodies[i];
					if (b3.BodyType == BodyType.Static)
					{
						b3._island = false;
					}
				}
			}
		}
		foreach (Body b4 in BodyList)
		{
			if (b4._island && b4.BodyType != BodyType.Static)
			{
				b4.Synchronize();
			}
		}
		ContactManager.FindNewContacts();
	}

	private void SolveTOI(ref TimeStep step, ref SolverIterations iterations)
	{
		Island.Reset(2 * Settings.MaxTOIContacts, Settings.MaxTOIContacts, 0, ContactManager);
		if (_stepComplete)
		{
			for (int i = 0; i < BodyList.Count; i++)
			{
				BodyList[i]._island = false;
				BodyList[i]._sweep.Alpha0 = 0f;
			}
			for (Contact c = ContactManager.ContactList.Next; c != ContactManager.ContactList; c = c.Next)
			{
				c.IslandFlag = false;
				c.TOIFlag = false;
				c._toiCount = 0;
				c._toi = 1f;
			}
		}
		TimeStep subStep = default;
		while (true)
		{
			Contact minContact = null;
			float minAlpha = 1f;
			for (Contact c2 = ContactManager.ContactList.Next; c2 != ContactManager.ContactList; c2 = c2.Next)
			{
				if (!c2.Enabled || c2._toiCount > Settings.MaxSubSteps)
				{
					continue;
				}
				float alpha;
				if (c2.TOIFlag)
				{
					alpha = c2._toi;
				}
				else
				{
					Fixture fA = c2.FixtureA;
					Fixture fB = c2.FixtureB;
					if (fA.IsSensor || fB.IsSensor)
					{
						continue;
					}
					Body bA = fA.Body;
					Body bB = fB.Body;
					BodyType typeA = bA.BodyType;
					BodyType typeB = bB.BodyType;
					bool activeA = bA.Awake && typeA != BodyType.Static;
					bool activeB = bB.Awake && typeB != BodyType.Static;
					if (!activeA && !activeB)
					{
						continue;
					}
					bool aHasCcdThreshold = !bA.IsBullet || bA.CCDThresholdVelocity > 0f;
					bool bHasCcdThreshold = !bB.IsBullet || bB.CCDThresholdVelocity > 0f;
					float sqrRelVel;
					if ((bA.IsBullet || bB.IsBullet) & aHasCcdThreshold & bHasCcdThreshold)
					{
						Vector2 velA = bA.GetLinearVelocityFromLocalPoint(fA.Shape.MassData.Centroid);
						Vector2 velB = bB.GetLinearVelocityFromLocalPoint(fB.Shape.MassData.Centroid);
						sqrRelVel = (velA - velB).LengthSquared();
					}
					else
					{
						sqrRelVel = 0f;
					}
					bool collideA = ((bA.IsBullet && sqrRelVel >= bA.CCDThresholdVelocity * bA.CCDThresholdVelocity) || typeA != BodyType.Dynamic) && !bA.IgnoreCCD;
					bool collideB = ((bB.IsBullet && sqrRelVel >= bB.CCDThresholdVelocity * bB.CCDThresholdVelocity) || typeB != BodyType.Dynamic) && !bB.IgnoreCCD;
					if (!collideA && !collideB)
					{
						continue;
					}
					float alpha2 = bA._sweep.Alpha0;
					if (bA._sweep.Alpha0 < bB._sweep.Alpha0)
					{
						alpha2 = bB._sweep.Alpha0;
						bA._sweep.Advance(alpha2);
					}
					else if (bB._sweep.Alpha0 < bA._sweep.Alpha0)
					{
						alpha2 = bA._sweep.Alpha0;
						bB._sweep.Advance(alpha2);
					}
					_input.ProxyA.Reset(fA.Shape, c2.ChildIndexA);
					_input.ProxyB.Reset(fB.Shape, c2.ChildIndexB);
					_input.SweepA = bA._sweep;
					_input.SweepB = bB._sweep;
					_input.TMax = 1f;
					TimeOfImpact.CalculateTimeOfImpact(out var output, ref _input);
					float beta = output.T;
					alpha = (c2._toi = ((output.State != TOIOutputState.Touching) ? 1f : Mathx.Min(alpha2 + (1f - alpha2) * beta, 1f)));
					c2.TOIFlag = true;
				}
				if (alpha < minAlpha)
				{
					minContact = c2;
					minAlpha = alpha;
				}
			}
			if (minContact == null || 0.9999988f < minAlpha)
			{
				break;
			}
			Fixture fA2 = minContact.FixtureA;
			Fixture fB2 = minContact.FixtureB;
			Body bA2 = fA2.Body;
			Body bB2 = fB2.Body;
			Sweep backup1 = bA2._sweep;
			Sweep backup2 = bB2._sweep;
			bA2.Advance(minAlpha);
			bB2.Advance(minAlpha);
			minContact.Update(ContactManager);
			minContact.TOIFlag = false;
			minContact._toiCount++;
			if (!minContact.Enabled || !minContact.IsTouching)
			{
				minContact.Enabled = false;
				bA2._sweep = backup1;
				bB2._sweep = backup2;
				bA2.SynchronizeTransform();
				bB2.SynchronizeTransform();
				continue;
			}
			bA2.Awake = true;
			bB2.Awake = true;
			Island.Clear();
			Island.Add(bA2);
			Island.Add(bB2);
			Island.Add(minContact);
			bA2._island = true;
			bB2._island = true;
			minContact.IslandFlag = true;
			Body[] bodies = new Body[2] { bA2, bB2 };
			for (int j = 0; j < 2; j++)
			{
				Body body = bodies[j];
				if (body.BodyType != BodyType.Dynamic)
				{
					continue;
				}
				for (ContactEdge ce = body.ContactList; ce != null; ce = ce.Next)
				{
					Contact contact = ce.Contact;
					if (Island.BodyCount == Island.BodyCapacity || Island.ContactCount == Island.ContactCapacity)
					{
						break;
					}
					if (!contact.IslandFlag)
					{
						Body other = ce.Other;
						if ((other.BodyType != BodyType.Dynamic || body.IsBullet || other.IsBullet) && !contact.FixtureA.IsSensor && !contact.FixtureB.IsSensor)
						{
							Sweep backup3 = other._sweep;
							if (!other._island)
							{
								other.Advance(minAlpha);
							}
							contact.Update(ContactManager);
							if (!contact.Enabled)
							{
								other._sweep = backup3;
								other.SynchronizeTransform();
							}
							else if (!contact.IsTouching)
							{
								other._sweep = backup3;
								other.SynchronizeTransform();
							}
							else
							{
								contact.IslandFlag = true;
								Island.Add(contact);
								if (!other._island)
								{
									other._island = true;
									if (other.BodyType != BodyType.Static)
									{
										other.Awake = true;
									}
									Island.Add(other);
								}
							}
						}
					}
				}
			}
			subStep.positionIterations = iterations.TOIPositionIterations;
			subStep.velocityIterations = iterations.TOIVelocityIterations;
			subStep.dt = (1f - minAlpha) * step.dt;
			subStep.inv_dt = 1f / subStep.dt;
			subStep.dtRatio = 1f;
			subStep.warmStarting = false;
			Island.SolveTOI(ref subStep, bA2.IslandIndex, bB2.IslandIndex);
			for (int k = 0; k < Island.BodyCount; k++)
			{
				Body body2 = Island.Bodies[k];
				body2._island = false;
				if (body2.BodyType == BodyType.Dynamic)
				{
					body2.Synchronize();
					for (ContactEdge ce2 = body2.ContactList; ce2 != null; ce2 = ce2.Next)
					{
						ce2.Contact.TOIFlag = false;
						ce2.Contact.IslandFlag = false;
					}
				}
			}
			ContactManager.FindNewContacts();
		}
		_stepComplete = true;
	}

	/// <summary>
	/// Add a rigid body.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public virtual void Add(Body body)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		if (body._world == this)
		{
			throw new ArgumentException("You are adding the same body more than once.", "body");
		}
		if (body._world != null)
		{
			throw new ArgumentException("body belongs to another world.", "body");
		}
		body._world = this;
		BodyList.Add(body);
		if (body.Enabled)
		{
			body.CreateProxies();
		}
		body.SetTransformIgnoreContacts(ref body._xf.p, body.Rotation);
		if (BodyAdded != null)
		{
			BodyAdded(this, body);
		}
		if (FixtureAdded != null)
		{
			for (int i = 0; i < body.FixtureList.Count; i++)
			{
				FixtureAdded(this, body, body.FixtureList[i]);
			}
		}
	}

	/// <summary>
	/// Destroy a rigid body.
	/// Warning: This automatically deletes all associated shapes and joints.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="body">The body.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public virtual void Remove(Body body)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		if (body.World != this)
		{
			throw new ArgumentException("You are removing a body that is not in the simulation.", "body");
		}
		JointEdge je = body.JointList;
		while (je != null)
		{
			JointEdge je2 = je;
			je = je.Next;
			Remove(je2.Joint);
		}
		body.JointList = null;
		ContactEdge ce = body.ContactList;
		while (ce != null)
		{
			ContactEdge ce2 = ce;
			ce = ce.Next;
			ContactManager.Destroy(ce2.Contact);
		}
		body.ContactList = null;
		body.onCollisionEventHandler = null;
		body.onSeparationEventHandler = null;
		if (body.Enabled)
		{
			body.DestroyProxies();
		}
		for (int i = 0; i < body.FixtureList.Count; i++)
		{
			if (FixtureRemoved != null)
			{
				FixtureRemoved(this, body, body.FixtureList[i]);
			}
		}
		body._world = null;
		BodyList.Remove(body);
		if (BodyRemoved != null)
		{
			BodyRemoved(this, body);
		}
	}

	/// <summary>
	/// Create a joint to constrain bodies together. This may cause the connected bodies to cease colliding.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="joint">The joint.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Add(Joint joint)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (joint == null)
		{
			throw new ArgumentNullException("joint");
		}
		if (JointList.Contains(joint))
		{
			throw new ArgumentException("You are adding the same joint more than once.", "joint");
		}
		JointList.Add(joint);
		joint.EdgeA.Joint = joint;
		joint.EdgeA.Other = joint.BodyB;
		joint.EdgeA.Prev = null;
		joint.EdgeA.Next = joint.BodyA.JointList;
		if (joint.BodyA.JointList != null)
		{
			joint.BodyA.JointList.Prev = joint.EdgeA;
		}
		joint.BodyA.JointList = joint.EdgeA;
		if (!joint.IsFixedType())
		{
			joint.EdgeB.Joint = joint;
			joint.EdgeB.Other = joint.BodyA;
			joint.EdgeB.Prev = null;
			joint.EdgeB.Next = joint.BodyB.JointList;
			if (joint.BodyB.JointList != null)
			{
				joint.BodyB.JointList.Prev = joint.EdgeB;
			}
			joint.BodyB.JointList = joint.EdgeB;
			Body bodyA = joint.BodyA;
			Body bodyB = joint.BodyB;
			if (!joint.CollideConnected)
			{
				for (ContactEdge edge = bodyB.ContactList; edge != null; edge = edge.Next)
				{
					if (edge.Other == bodyA)
					{
						edge.Contact.FilterFlag = true;
					}
				}
			}
		}
		if (JointAdded != null)
		{
			JointAdded(this, joint);
		}
	}

	/// <summary>
	/// Destroy a joint. This may cause the connected bodies to begin colliding.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="joint">The joint.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Remove(Joint joint)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (joint == null)
		{
			throw new ArgumentNullException("joint");
		}
		if (!JointList.Contains(joint))
		{
			throw new ArgumentException("You are removing a joint that is not in the simulation.", "joint");
		}
		bool collideConnected = joint.CollideConnected;
		JointList.Remove(joint);
		Body bodyA = joint.BodyA;
		Body bodyB = joint.BodyB;
		bodyA.Awake = true;
		if (!joint.IsFixedType())
		{
			bodyB.Awake = true;
		}
		if (joint.EdgeA.Prev != null)
		{
			joint.EdgeA.Prev.Next = joint.EdgeA.Next;
		}
		if (joint.EdgeA.Next != null)
		{
			joint.EdgeA.Next.Prev = joint.EdgeA.Prev;
		}
		if (joint.EdgeA == bodyA.JointList)
		{
			bodyA.JointList = joint.EdgeA.Next;
		}
		joint.EdgeA.Prev = null;
		joint.EdgeA.Next = null;
		if (!joint.IsFixedType())
		{
			if (joint.EdgeB.Prev != null)
			{
				joint.EdgeB.Prev.Next = joint.EdgeB.Next;
			}
			if (joint.EdgeB.Next != null)
			{
				joint.EdgeB.Next.Prev = joint.EdgeB.Prev;
			}
			if (joint.EdgeB == bodyB.JointList)
			{
				bodyB.JointList = joint.EdgeB.Next;
			}
			joint.EdgeB.Prev = null;
			joint.EdgeB.Next = null;
		}
		if (!joint.IsFixedType() && !collideConnected)
		{
			for (ContactEdge edge = bodyB.ContactList; edge != null; edge = edge.Next)
			{
				if (edge.Other == bodyA)
				{
					edge.Contact.FilterFlag = true;
				}
			}
		}
		if (JointRemoved != null)
		{
			JointRemoved(this, joint);
		}
	}

	/// <summary>
	/// Add a rigid body.
	/// </summary>
	/// <returns></returns>
	public void AddAsync(Body body)
	{
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		if (IsLocked)
		{
			_bodyAddList.Add(body);
		}
		else
		{
			Add(body);
		}
	}

	/// <summary>
	/// Destroy a rigid body.
	/// Warning: This automatically deletes all associated shapes and joints.
	/// </summary>
	/// <param name="body">The body.</param>
	public void RemoveAsync(Body body)
	{
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		if (!_bodyAddList.Remove(body))
		{
			if (IsLocked)
			{
				_bodyRemoveList.Add(body);
			}
			else
			{
				Remove(body);
			}
		}
	}

	/// <summary>
	/// Create a joint to constrain bodies together. This may cause the connected bodies to cease colliding.
	/// </summary>
	/// <param name="joint">The joint.</param>
	public void AddAsync(Joint joint)
	{
		if (joint == null)
		{
			throw new ArgumentNullException("joint");
		}
		if (!_jointAddList.Remove(joint))
		{
			if (IsLocked)
			{
				_jointAddList.Add(joint);
			}
			else
			{
				Add(joint);
			}
		}
	}

	/// <summary>
	/// Destroy a joint. This may cause the connected bodies to begin colliding.
	/// </summary>
	/// <param name="joint">The joint.</param>
	public void RemoveAsync(Joint joint)
	{
		if (joint == null)
		{
			throw new ArgumentNullException("joint");
		}
		if (IsLocked)
		{
			_jointRemoveList.Add(joint);
		}
		else
		{
			Remove(joint);
		}
	}

	/// <summary>
	/// All Async adds and removes are cached by the World during a World step.
	/// To process the changes before the world updates again, call this method.
	/// </summary>
	public void ProcessChanges()
	{
		if (_bodyAddList.Count > 0)
		{
			foreach (Body body in _bodyAddList)
			{
				Add(body);
			}
			_bodyAddList.Clear();
		}
		if (_jointAddList.Count > 0)
		{
			foreach (Joint joint in _jointAddList)
			{
				Add(joint);
			}
			_jointAddList.Clear();
		}
		if (_bodyRemoveList.Count > 0)
		{
			foreach (Body body2 in _bodyRemoveList)
			{
				Remove(body2);
			}
			_bodyRemoveList.Clear();
		}
		if (_jointRemoveList.Count <= 0)
		{
			return;
		}
		foreach (Joint joint2 in _jointRemoveList)
		{
			Remove(joint2);
		}
		_jointRemoveList.Clear();
	}

	/// <summary>
	/// Take a time step. This performs collision detection, integration,
	/// and consraint solution.
	/// </summary>
	/// <param name="dt">The amount of time to simulate, this should not vary.</param>
	public void Step(TimeSpan dt)
	{
		Step((float)dt.TotalSeconds);
	}

	/// <summary>
	/// Take a time step. This performs collision detection, integration,
	/// and consraint solution.
	/// </summary>
	/// <param name="dt">The amount of time to simulate, this should not vary.</param>
	public void Step(TimeSpan dt, ref SolverIterations iterations)
	{
		Step((float)dt.TotalSeconds, ref iterations);
	}

	/// <summary>
	/// Take a time step. This performs collision detection, integration,
	/// and consraint solution.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="dt">The amount of time to simulate in seconds, this should not vary.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Step(float dt)
	{
		SolverIterations iterations = new SolverIterations
		{
			PositionIterations = Settings.PositionIterations,
			VelocityIterations = Settings.VelocityIterations,
			TOIPositionIterations = Settings.TOIPositionIterations,
			TOIVelocityIterations = Settings.TOIVelocityIterations
		};
		Step(dt, ref iterations);
	}

	/// <summary>
	/// Take a time step. This performs collision detection, integration,
	/// and consraint solution.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="dt">The amount of time to simulate in seconds, this should not vary.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Step(float dt, ref SolverIterations iterations)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (!Enabled)
		{
			return;
		}
		_watch.Start();
		ProcessChanges();
		AddRemoveTime = TimeSpan.FromTicks(_watch.ElapsedTicks);
		if (_worldHasNewFixture)
		{
			ContactManager.FindNewContacts();
			_worldHasNewFixture = false;
		}
		NewContactsTime = TimeSpan.FromTicks(_watch.ElapsedTicks) - AddRemoveTime;
		TimeStep step = default;
		step.positionIterations = iterations.PositionIterations;
		step.velocityIterations = iterations.VelocityIterations;
		step.dt = dt;
		step.inv_dt = ((dt > 0f) ? (1f / dt) : 0f);
		step.dtRatio = _invDt0 * dt;
		step.warmStarting = true;
		IsLocked = true;
		try
		{
			for (int i = 0; i < ControllerList.Count; i++)
			{
				ControllerList[i].Update(dt);
			}
			ControllersUpdateTime = TimeSpan.FromTicks(_watch.ElapsedTicks) - (AddRemoveTime + NewContactsTime);
			ContactManager.Collide();
			ContactsUpdateTime = TimeSpan.FromTicks(_watch.ElapsedTicks) - (AddRemoveTime + NewContactsTime + ControllersUpdateTime);
			if (_stepComplete && step.dt > 0f)
			{
				Solve(ref step);
			}
			SolveUpdateTime = TimeSpan.FromTicks(_watch.ElapsedTicks) - (AddRemoveTime + NewContactsTime + ControllersUpdateTime + ContactsUpdateTime);
			if (Settings.ContinuousPhysics && step.dt > 0f)
			{
				SolveTOI(ref step, ref iterations);
			}
			ContinuousPhysicsTime = TimeSpan.FromTicks(_watch.ElapsedTicks) - (AddRemoveTime + NewContactsTime + ControllersUpdateTime + ContactsUpdateTime + SolveUpdateTime);
			if (step.dt > 0f)
			{
				Fluid.Update(dt);
			}
			ClearForces();
		}
		finally
		{
			IsLocked = false;
		}
		if (step.dt > 0f)
		{
			_invDt0 = step.inv_dt;
		}
		_watch.Stop();
		UpdateTime = TimeSpan.FromTicks(_watch.ElapsedTicks);
		_watch.Reset();
	}

	/// <summary>
	/// Call this after you are done with time steps to clear the forces. You normally
	/// call this after each call to Step, unless you are performing sub-steps. By default,
	/// forces will be automatically cleared, so you don't need to call this function.
	/// </summary>
	public void ClearForces()
	{
		for (int i = 0; i < BodyList.Count; i++)
		{
			Body body = BodyList[i];
			body._force = Vector2.Zero;
			body._torque = 0f;
		}
	}

	/// <summary>
	/// Query the world for all fixtures that potentially overlap the provided AABB.
	///
	/// Inside the callback:
	/// Return true: Continues the query
	/// Return false: Terminate the query
	/// </summary>
	/// <param name="callback">A user implemented callback class.</param>
	/// <param name="aabb">The aabb query box.</param>
	public void QueryAABB(Func<Fixture, bool> callback, ref AABB aabb, Category categories = Category.All)
	{
		_queryAABBCallback.Value = callback;
		ContactManager.BroadPhase.Query(_queryAABBCallbackBroadPhaseWrapper, ref aabb, categories, out var _, null);
		_queryAABBCallback.Value = null;
	}

	/// <summary>
	/// Ray-cast the world for all fixtures in the path of the ray. Your callback
	/// controls whether you get the closest point, any point, or n-points.
	/// The ray-cast ignores shapes that contain the starting point.
	///
	/// Inside the callback:
	/// return -1: ignore this fixture and continue
	/// return 0: terminate the ray cast
	/// return fraction: clip the ray to this point
	/// return 1: don't clip the ray and continue
	/// </summary>
	/// <param name="callback">A user implemented callback class.</param>
	/// <param name="point1">The ray starting point.</param>
	/// <param name="point2">The ray ending point.</param>
	public void RayCast(Func<Fixture, Vector2, Vector2, float, float> callback, Vector2 point1, Vector2 point2, Category categories = Category.All, float radius = 0f)
	{
		RayCastInput input = default;
		input.MaxFraction = 1f;
		input.Point1 = point1;
		input.Point2 = point2;
		input.Radius = radius;
		_rayCastCallback.Value = callback;
		ContactManager.BroadPhase.RayCast(_rayCastCallbackBroadPhaseWrapper, ref input, categories, out var _, null);
		_rayCastCallback.Value = null;
	}

	/// <summary>
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Add(Controller controller)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (controller == null)
		{
			throw new ArgumentNullException("controller");
		}
		if (controller.World == this)
		{
			throw new ArgumentException("You are adding the same controller more than once.", "controller");
		}
		if (controller.World != null)
		{
			throw new ArgumentException("Controller belongs to another world.", "controller");
		}
		controller.World = this;
		ControllerList.Add(controller);
		if (ControllerAdded != null)
		{
			ControllerAdded(this, controller);
		}
	}

	/// <summary>
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Remove(Controller controller)
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (controller == null)
		{
			throw new ArgumentNullException("controller");
		}
		if (controller.World != this)
		{
			throw new ArgumentException("You are removing a controller that is not in the simulation.", "controller");
		}
		controller.World = null;
		ControllerList.Remove(controller);
		if (ControllerRemoved != null)
		{
			ControllerRemoved(this, controller);
		}
	}

	public Fixture TestPoint(Vector2 point, Category categories = Category.All)
	{
		Vector2 d = new Vector2(1.1920929E-07f, 1.1920929E-07f);
		AABB aabb = default;
		aabb.LowerBound = point - d;
		aabb.UpperBound = point + d;
		_point1.Value = point;
		QueryAABB(TestPointCallback, ref aabb, categories);
		Fixture ret = _myFixture.Value;
		_myFixture.Value = null;
		return ret;
	}

	private bool TestPointCallback(Fixture fixture)
	{
		Vector2 point = _point1.Value;
		bool inside = fixture.TestPoint(ref point);
		_point1.Value = point;
		if (inside)
		{
			_myFixture.Value = fixture;
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns a list of fixtures that are at the specified point.
	/// </summary>
	/// <param name="point">The point.</param>
	/// <returns></returns>
	public List<Fixture> TestPointAll(Vector2 point, Category categories = Category.All)
	{
		Vector2 d = new Vector2(1.1920929E-07f, 1.1920929E-07f);
		AABB aabb = default;
		aabb.LowerBound = point - d;
		aabb.UpperBound = point + d;
		_point2.Value = point;
		List<Fixture> ret = new List<Fixture>();
		_testPointAllFixtures.Value = ret;
		QueryAABB(TestPointAllCallback, ref aabb, categories);
		_testPointAllFixtures.Value = null;
		return ret;
	}

	/// <summary>
	/// Outputs a list of fixtures that are at the specified point.
	/// </summary>
	/// <param name="point">The point.</param>
	/// <returns></returns>
	public void TestPointAll(Vector2 point, List<Fixture> fixtures, Category categories = Category.All)
	{
		Vector2 d = new Vector2(1.1920929E-07f, 1.1920929E-07f);
		AABB aabb = default;
		aabb.LowerBound = point - d;
		aabb.UpperBound = point + d;
		_point2.Value = point;
		_testPointAllFixtures.Value = fixtures;
		QueryAABB(TestPointAllCallback, ref aabb, categories);
		_testPointAllFixtures.Value = null;
	}

	private bool TestPointAllCallback(Fixture fixture)
	{
		Vector2 point = _point2.Value;
		bool inside = fixture.TestPoint(ref point);
		_point2.Value = point;
		if (inside)
		{
			_testPointAllFixtures.Value.Add(fixture);
		}
		return true;
	}

	/// Shift the world origin. Useful for large worlds.
	/// The body shift formula is: position -= newOrigin
	/// @param newOrigin the new origin with respect to the old origin
	/// Warning: Calling this method mid-update might cause a crash.
	public void ShiftOrigin(Vector2 newOrigin)
	{
		foreach (Body b in BodyList)
		{
			b._xf.p -= newOrigin;
			b._sweep.C0 -= newOrigin;
			b._sweep.C -= newOrigin;
		}
		foreach (Joint joint in JointList)
		{
		}
		ContactManager.BroadPhase.ShiftOrigin(newOrigin);
	}

	/// <summary>
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Clear()
	{
		if (IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		ProcessChanges();
		for (int i = BodyList.Count - 1; i >= 0; i--)
		{
			Remove(BodyList[i]);
		}
		for (int i2 = ControllerList.Count - 1; i2 >= 0; i2--)
		{
			Remove(ControllerList[i2]);
		}
	}

	/// <summary>
	/// Asserts to make sure the calling thread is on the
	/// </summary>
	[Conditional("DEBUG")]
	public void AssertOnPhysicsThread()
	{
	}

	public virtual Body CreateBody(Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = new Body();
		body.Position = position;
		body.Rotation = rotation;
		body.BodyType = bodyType;
		AddAsync(body);
		return body;
	}

	public Body CreateEdge(Vector2 start, Vector2 end)
	{
		Body body = CreateBody();
		body.CreateEdge(start, end);
		return body;
	}

	public Body CreateChainShape(Vertices vertices, Vector2 position = default(Vector2))
	{
		Body body = CreateBody(position);
		body.CreateChainShape(vertices);
		return body;
	}

	public Body CreateLoopShape(Vertices vertices, Vector2 position = default(Vector2))
	{
		Body body = CreateBody(position);
		body.CreateLoopShape(vertices);
		return body;
	}

	public Body CreateRectangle(float width, float height, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		if (width <= 0f)
		{
			throw new ArgumentOutOfRangeException("width", "Width must be more than 0 meters");
		}
		if (height <= 0f)
		{
			throw new ArgumentOutOfRangeException("height", "Height must be more than 0 meters");
		}
		Body body = CreateBody(position, rotation, bodyType);
		Vertices rectangleVertices = PolygonTools.CreateRectangle(width / 2f, height / 2f);
		body.CreatePolygon(rectangleVertices, density);
		return body;
	}

	public Body CreateCircle(float radius, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreateCircle(radius, density);
		return body;
	}

	public Body CreateEllipse(float xRadius, float yRadius, int edges, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreateEllipse(xRadius, yRadius, edges, density);
		return body;
	}

	public Body CreatePolygon(Vertices vertices, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreatePolygon(vertices, density);
		return body;
	}

	public Body CreateCompoundPolygon(List<Vertices> list, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreateCompoundPolygon(list, density);
		return body;
	}

	public Body CreateGear(float radius, int numberOfTeeth, float tipPercentage, float toothHeight, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Vertices gearPolygon = PolygonTools.CreateGear(radius, numberOfTeeth, tipPercentage, toothHeight);
		if (!gearPolygon.IsConvex())
		{
			List<Vertices> list = Triangulate.ConvexPartition(gearPolygon, TriangulationAlgorithm.Earclip);
			return CreateCompoundPolygon(list, density, position, rotation, bodyType);
		}
		return CreatePolygon(gearPolygon, density, position, rotation, bodyType);
	}

	public Body CreateCapsule(float height, float topRadius, int topEdges, float bottomRadius, int bottomEdges, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Vertices verts = PolygonTools.CreateCapsule(height, topRadius, topEdges, bottomRadius, bottomEdges);
		if (verts.Count >= 8)
		{
			List<Vertices> vertList = Triangulate.ConvexPartition(verts, TriangulationAlgorithm.Earclip);
			return CreateCompoundPolygon(vertList, density, position, rotation, bodyType);
		}
		return CreatePolygon(verts, density, position, rotation, bodyType);
	}

	public Body CreateCapsule(float height, float endRadius, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Vertices rectangle = PolygonTools.CreateRectangle(endRadius, height / 2f);
		List<Vertices> list = new List<Vertices>();
		list.Add(rectangle);
		Body body = CreateCompoundPolygon(list, density, position, rotation, bodyType);
		body.CreateCircle(endRadius, density, new Vector2(0f, height / 2f));
		body.CreateCircle(endRadius, density, new Vector2(0f, 0f - height / 2f));
		return body;
	}

	public Body CreateRoundedRectangle(float width, float height, float xRadius, float yRadius, int segments, float density, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Vertices verts = PolygonTools.CreateRoundedRectangle(width, height, xRadius, yRadius, segments);
		if (verts.Count >= 8)
		{
			List<Vertices> vertList = Triangulate.ConvexPartition(verts, TriangulationAlgorithm.Earclip);
			return CreateCompoundPolygon(vertList, density, position, rotation, bodyType);
		}
		return CreatePolygon(verts, density, position, rotation, bodyType);
	}

	public Body CreateLineArc(float radians, int sides, float radius, bool closed = false, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreateLineArc(radians, sides, radius, closed);
		return body;
	}

	public Body CreateSolidArc(float density, float radians, int sides, float radius, Vector2 position = default(Vector2), float rotation = 0f, BodyType bodyType = BodyType.Static)
	{
		Body body = CreateBody(position, rotation, bodyType);
		body.CreateSolidArc(density, radians, sides, radius);
		return body;
	}

	/// <summary>
	/// Creates a chain.
	/// </summary>
	/// <param name="start">The start.</param>
	/// <param name="end">The end.</param>
	/// <param name="linkWidth">The width.</param>
	/// <param name="linkHeight">The height.</param>
	/// <param name="numberOfLinks">The number of links.</param>
	/// <param name="linkDensity">The link density.</param>
	/// <param name="attachRopeJoint">Creates a rope joint between start and end. This enforces the length of the rope. Said in another way: it makes the rope less bouncy.</param>
	/// <returns></returns>
	public VertexPath CreateChain(Vector2 start, Vector2 end, float linkWidth, float linkHeight, int numberOfLinks, float linkDensity, bool attachRopeJoint)
	{
		VertexPath path = new VertexPath();
		path.Add(start);
		path.Add(end);
		PolygonShape shape = new PolygonShape(PolygonTools.CreateRectangle(linkWidth, linkHeight), linkDensity);
		List<Body> chainLinks = PathManager.EvenlyDistributeShapesAlongPath(this, path, shape, BodyType.Dynamic, numberOfLinks);
		PathManager.AttachBodiesWithRevoluteJoint(this, chainLinks, new Vector2(0f, 0f - linkHeight), new Vector2(0f, linkHeight), connectFirstAndLast: false, collideConnected: false);
		if (attachRopeJoint)
		{
			JointFactory.CreateRopeJoint(this, chainLinks[0], chainLinks[chainLinks.Count - 1], Vector2.Zero, Vector2.Zero);
		}
		return path;
	}
}
