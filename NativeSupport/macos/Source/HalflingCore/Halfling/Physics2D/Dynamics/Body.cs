using System;
using System.Collections.Generic;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Decomposition;
using Halfling.Physics2D.Common.Maths;
using Halfling.Physics2D.Common.PhysicsLogic;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Physics2D.Dynamics.Joints;

namespace Halfling.Physics2D.Dynamics;

/// <summary>
/// An easy to use factory for creating bodies
/// </summary>
public class Body
{
	private BodyType _bodyType;

	private float _inertia;

	private float _mass;

	private bool _sleepingAllowed;

	private bool _awake;

	private bool _fixedRotation;

	internal int _proxyId = -1;

	internal bool _enabled;

	internal float _angularVelocity;

	internal Vector2 _linearVelocity;

	internal Vector2 _force;

	internal float _invI;

	internal float _invMass;

	internal float _sleepTime;

	internal Sweep _sweep;

	internal float _torque;

	internal World _world;

	internal Transform _xf;

	internal bool _island;

	internal int _lock;

	internal int _lockOrder;

	public ControllerFilter ControllerFilter = new ControllerFilter(ControllerCategory.All);

	/// <summary>
	/// Set the user data. Use this to store your application specific data.
	/// </summary>
	/// <value>The user data.</value>
	public object? UserData;

	/// <summary>
	/// Gets all the fixtures attached to this body.
	/// </summary>
	/// <value>The fixture list.</value>
	public readonly List<Fixture> FixtureList;

	internal Transform _displacement;

	internal OnCollisionEventHandler onCollisionEventHandler;

	internal OnSeparationEventHandler onSeparationEventHandler;

	public World World => _world;

	public int IslandIndex { get; set; }

	/// <summary>
	/// Gets or sets whether the whole body will be stored in the broad phase as opposed to the individual fixtures.
	/// Bodies that have a lot of fixtures may want to set this to true.
	/// </summary>
	public bool UseWholeBodyBroadPhase
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			if (field || (Enabled && World != null))
			{
				DestroyProxies();
				if (World != null)
				{
					DestroyContacts();
				}
			}
			field = value;
			if (field)
			{
				FixtureTree = new DynamicTree<BodyFixtureProxy>();
			}
			else
			{
				FixtureTree = null;
			}
			if (field || (Enabled && World != null))
			{
				CreateProxies();
			}
		}
	}

	/// <summary>
	/// Gets the total number revolutions the body has made.
	/// </summary>
	/// <value>The revolutions.</value>
	public float Revolutions => Rotation / (float)Math.PI;

	/// <summary>
	/// Gets or sets the body type.
	/// Warning: This property is readonly during callbacks.
	/// </summary>
	/// <value>The type of body.</value>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public BodyType BodyType
	{
		get
		{
			return _bodyType;
		}
		set
		{
			if (World != null && World.IsLocked)
			{
				throw new InvalidOperationException("The World is locked.");
			}
			if (_bodyType == value)
			{
				return;
			}
			_bodyType = value;
			if (AutoResetMassData)
			{
				ResetMassData();
			}
			if (_bodyType == BodyType.Static)
			{
				_linearVelocity = Vector2.Zero;
				_angularVelocity = 0f;
				_sweep.A0 = _sweep.A;
				_sweep.C0 = _sweep.C;
				Synchronize();
			}
			Awake = true;
			_force = Vector2.Zero;
			_torque = 0f;
			ContactEdge ce = ContactList;
			while (ce != null)
			{
				ContactEdge ce2 = ce;
				ce = ce.Next;
				World.ContactManager.Destroy(ce2.Contact);
			}
			ContactList = null;
			if (World == null)
			{
				return;
			}
			if (UseWholeBodyBroadPhase)
			{
				World.ContactManager.BroadPhase.TouchProxy(_proxyId);
				return;
			}
			foreach (Fixture fixture in FixtureList)
			{
				fixture.TouchProxies(World.ContactManager.BroadPhase);
			}
		}
	}

	/// <summary>
	/// Get or sets the linear velocity of the center of mass.
	/// </summary>
	/// <value>The linear velocity.</value>
	public Vector2 LinearVelocity
	{
		get
		{
			return _linearVelocity;
		}
		set
		{
			if (_bodyType != BodyType.Static && !value.Equals(_linearVelocity))
			{
				if (Vector2.Dot(value, value) > 0f)
				{
					Awake = true;
				}
				_linearVelocity = value;
			}
		}
	}

	/// <summary>
	/// The 0-1 value representing the body's current progress through its sweep.
	/// </summary>
	public float SweepFraction => _sweep.Alpha0;

	/// <summary>
	/// Gets or sets the angular velocity. Radians/second.
	/// </summary>
	/// <value>The angular velocity.</value>
	public float AngularVelocity
	{
		get
		{
			return _angularVelocity;
		}
		set
		{
			if (_bodyType != BodyType.Static)
			{
				if (value * value > 0f)
				{
					Awake = true;
				}
				_angularVelocity = value;
			}
		}
	}

	/// <summary>
	/// Gets the current linear acceleration.
	/// </summary>
	public Vector2 LinearAcceleration => _force / Mass;

	/// <summary>
	/// Gets the current angular acceleration.
	/// </summary>
	public float AngularAcceleration => _torque / Inertia;

	/// <summary>
	/// The solver used to apply drag to the body's linear velocity, if any.
	/// </summary>
	public ILinearDragSolver? LinearDragSolver { get; set; }

	/// <summary>
	/// The solver used to apply drag to the body's angular velocity, if any.
	/// </summary>
	public IAngularDragSolver? AngularDragSolver { get; set; }

	/// <summary>
	/// The source for linear and angular drag strength factors, if any.
	/// </summary>
	public IDragFactorSource? DragFactorSource { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether this body should be included in the CCD solver.
	/// </summary>
	/// <value><c>true</c> if this instance is included in CCD; otherwise, <c>false</c>.</value>
	public bool IsBullet { get; set; }

	/// <summary>
	/// Gets or sets the relative velocity above which the CCD solver should be used.
	/// Requires IsBullet to be true.
	/// </summary>
	public float CCDThresholdVelocity { get; set; }

	/// <summary>
	/// You can disable sleeping on this body. If you disable sleeping, the
	/// body will be woken.
	/// </summary>
	/// <value><c>true</c> if sleeping is allowed; otherwise, <c>false</c>.</value>
	public bool SleepingAllowed
	{
		get
		{
			return _sleepingAllowed;
		}
		set
		{
			if (!value)
			{
				Awake = true;
			}
			_sleepingAllowed = value;
		}
	}

	/// <summary>
	/// Set the sleep state of the body. A sleeping body has very
	/// low CPU cost.
	/// </summary>
	/// <value><c>true</c> if awake; otherwise, <c>false</c>.</value>
	public bool Awake
	{
		get
		{
			return _awake;
		}
		set
		{
			if (value)
			{
				if (!_awake)
				{
					_sleepTime = 0f;
				}
			}
			else
			{
				ResetDynamics();
				_sleepTime = 0f;
			}
			if (value != _awake)
			{
				_awake = value;
				OnAwakeChanged?.Invoke(World, this);
			}
		}
	}

	/// <summary>
	/// Set the active state of the body. An inactive body is not
	/// simulated and cannot be collided with or woken up.
	/// If you pass a flag of true, all fixtures will be added to the
	/// broad-phase.
	/// If you pass a flag of false, all fixtures will be removed from
	/// the broad-phase and all contacts will be destroyed.
	/// Fixtures and joints are otherwise unaffected. You may continue
	/// to create/destroy fixtures and joints on inactive bodies.
	/// Fixtures on an inactive body are implicitly inactive and will
	/// not participate in collisions, ray-casts, or queries.
	/// Joints connected to an inactive body are implicitly inactive.
	/// An inactive body is still owned by a b2World object and remains
	/// in the body list.
	/// Warning: This property is readonly during callbacks.
	/// </summary>
	/// <value><c>true</c> if active; otherwise, <c>false</c>.</value>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public bool Enabled
	{
		get
		{
			return _enabled;
		}
		set
		{
			if (World != null && World.IsLocked)
			{
				throw new InvalidOperationException("The World is locked.");
			}
			if (value == _enabled)
			{
				return;
			}
			_enabled = value;
			if (Enabled)
			{
				if (UseWholeBodyBroadPhase || World != null)
				{
					CreateProxies();
				}
			}
			else if (UseWholeBodyBroadPhase || World != null)
			{
				DestroyProxies();
				if (World != null)
				{
					DestroyContacts();
				}
			}
		}
	}

	/// <summary>
	/// Set this body to have fixed rotation. This causes the mass
	/// to be reset.
	/// </summary>
	/// <value><c>true</c> if it has fixed rotation; otherwise, <c>false</c>.</value>
	public bool FixedRotation
	{
		get
		{
			return _fixedRotation;
		}
		set
		{
			if (_fixedRotation != value)
			{
				_fixedRotation = value;
				_angularVelocity = 0f;
				if (AutoResetMassData)
				{
					ResetMassData();
				}
			}
		}
	}

	public DynamicTree<BodyFixtureProxy>? FixtureTree { get; private set; }

	/// <summary>
	/// Get the list of all joints attached to this body.
	/// </summary>
	/// <value>The joint list.</value>
	public JointEdge JointList { get; internal set; }

	/// <summary>
	/// Get the list of all contacts attached to this body.
	/// Warning: this list changes during the time step and you may
	/// miss some collisions if you don't use ContactListener.
	/// </summary>
	/// <value>The contact list.</value>
	public ContactEdge? ContactList { get; internal set; }

	/// <summary>
	/// Get the world body origin position.
	/// </summary>
	/// <returns>Return the world position of the body's origin.</returns>
	public Vector2 Position
	{
		get
		{
			return _xf.p;
		}
		set
		{
			if (World == null)
			{
				_xf.p = value;
			}
			else
			{
				SetTransform(ref value, Rotation);
			}
		}
	}

	/// <summary>
	/// Get the angle in radians.
	/// </summary>
	/// <returns>Return the current world rotation angle in radians.</returns>
	public float Rotation
	{
		get
		{
			return _sweep.A;
		}
		set
		{
			if (World == null)
			{
				_sweep.A = value;
			}
			else
			{
				SetTransform(ref _xf.p, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets a value indicating whether this body ignores gravity.
	/// </summary>
	/// <value><c>true</c> if  it ignores gravity; otherwise, <c>false</c>.</value>
	public bool IgnoreGravity { get; set; }

	/// <summary>
	/// Get the world position of the center of mass.
	/// </summary>
	/// <value>The world position.</value>
	public Vector2 WorldCenter => _sweep.C;

	/// <summary>
	/// Get the local position of the center of mass.
	/// Warning: This property is readonly during callbacks.
	/// </summary>
	/// <value>The local position.</value>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public Vector2 LocalCenter
	{
		get
		{
			return _sweep.LocalCenter;
		}
		set
		{
			if (World != null && World.IsLocked)
			{
				throw new InvalidOperationException("The World is locked.");
			}
			if (_bodyType == BodyType.Dynamic)
			{
				Vector2 oldCenter = _sweep.C;
				_sweep.LocalCenter = value;
				_sweep.C0 = (_sweep.C = Transform.Multiply(ref _sweep.LocalCenter, ref _xf));
				Vector2 a = _sweep.C - oldCenter;
				_linearVelocity += new Vector2((0f - _angularVelocity) * a.Y, _angularVelocity * a.X);
			}
		}
	}

	/// <summary>
	/// Gets or sets the mass. Usually in kilograms (kg).
	/// Warning: This property is readonly during callbacks.
	/// </summary>
	/// <value>The mass.</value>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public float Mass
	{
		get
		{
			return _mass;
		}
		set
		{
			if (World != null && World.IsLocked)
			{
				throw new InvalidOperationException("The World is locked.");
			}
			if (_bodyType == BodyType.Dynamic)
			{
				_mass = value;
				if (_mass <= 0f)
				{
					_mass = 1f;
				}
				_invMass = 1f / _mass;
			}
		}
	}

	/// <summary>
	/// Get or set the rotational inertia of the body about the local origin. usually in kg-m^2.
	/// Warning: This property is readonly during callbacks.
	/// </summary>
	/// <value>The inertia.</value>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public float Inertia
	{
		get
		{
			return _inertia + Mass * Vector2.Dot(_sweep.LocalCenter, _sweep.LocalCenter);
		}
		set
		{
			if (World != null && World.IsLocked)
			{
				throw new InvalidOperationException("The World is locked.");
			}
			if (_bodyType == BodyType.Dynamic && value > 0f && !_fixedRotation)
			{
				_inertia = value - Mass * Vector2.Dot(LocalCenter, LocalCenter);
				_invI = 1f / _inertia;
			}
		}
	}

	/// <summary>
	/// Gets the rotational inertia of the body about its center of mass. usually in kg-m^2
	/// </summary>
	public float IntertiaAboutCentroid => _inertia;

	public bool IgnoreCCD { get; set; }

	/// <summary>
	/// Gets or sets whether the mass data of this Body will be automatically reset when its fixtures are added or removed.
	/// </summary>
	public bool AutoResetMassData { get; set; } = true;

	/// <summary>
	/// Invoked when the body either wakes up or goes to sleep.
	/// </summary>
	public event BodyDelegate? OnAwakeChanged;

	public event OnCollisionEventHandler OnCollision
	{
		add
		{
			onCollisionEventHandler = (OnCollisionEventHandler)Delegate.Combine(onCollisionEventHandler, value);
		}
		remove
		{
			onCollisionEventHandler = (OnCollisionEventHandler)Delegate.Remove(onCollisionEventHandler, value);
		}
	}

	public event OnSeparationEventHandler OnSeparation
	{
		add
		{
			onSeparationEventHandler = (OnSeparationEventHandler)Delegate.Combine(onSeparationEventHandler, value);
		}
		remove
		{
			onSeparationEventHandler = (OnSeparationEventHandler)Delegate.Remove(onSeparationEventHandler, value);
		}
	}

	public Body()
	{
		FixtureList = new List<Fixture>();
		_enabled = true;
		_awake = true;
		_sleepingAllowed = true;
		_xf.q = Complex.One;
		BodyType = BodyType.Static;
	}

	/// <summary>
	/// Destroy the attached contacts.
	/// </summary>
	private void DestroyContacts()
	{
		ContactEdge ce = ContactList;
		while (ce != null)
		{
			ContactEdge ce2 = ce;
			ce = ce.Next;
			World.ContactManager.Destroy(ce2.Contact);
		}
		ContactList = null;
	}

	/// <summary>
	/// Resets the dynamics of this body.
	/// Sets torque, force and linear/angular velocity to 0
	/// </summary>
	public void ResetDynamics()
	{
		_torque = 0f;
		_angularVelocity = 0f;
		_force = Vector2.Zero;
		_linearVelocity = Vector2.Zero;
	}

	internal void CreateProxies()
	{
		if (UseWholeBodyBroadPhase)
		{
			BodyFixtureProxy proxy = default;
			proxy.AABB = FixtureTree.RootAABB;
			AABB.Transform(ref _xf, ref proxy.AABB);
			proxy.Body = this;
			proxy.ProxyId = 0;
			proxy.Fixture = null;
			proxy.ChildIndex = -1;
			_proxyId = _world.ContactManager.BroadPhase.AddProxy(ref proxy.AABB, FixtureTree.RootCategories, FixtureTree.RootCollidesWith);
			_world.ContactManager.BroadPhase.SetProxy(_proxyId, ref proxy);
		}
		else
		{
			IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
			for (int i = 0; i < FixtureList.Count; i++)
			{
				FixtureList[i].CreateProxies(broadPhase, ref _xf);
			}
		}
	}

	internal void DestroyProxies()
	{
		if (UseWholeBodyBroadPhase)
		{
			_world.ContactManager.BroadPhase.RemoveProxy(_proxyId);
			_proxyId = -1;
			return;
		}
		IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].DestroyProxies(broadPhase);
		}
	}

	/// <summary>
	///  Warning: This method is locked during callbacks.
	///  </summary>&gt;
	///  <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void Add(Fixture fixture)
	{
		if (World != null && World.IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (fixture == null)
		{
			throw new ArgumentNullException("fixture");
		}
		if (fixture.Body != null)
		{
			if (fixture.Body == this)
			{
				throw new ArgumentException("You are adding the same fixture more than once.", "fixture");
			}
			throw new ArgumentException("fixture belongs to another body.", "fixture");
		}
		fixture.Body = this;
		FixtureList.Add(fixture);
		if (AutoResetMassData && fixture.Shape._density > 0f)
		{
			ResetMassData();
		}
		if (UseWholeBodyBroadPhase)
		{
			Transform t = Transform.Identity;
			fixture.CreateProxies(FixtureTree, ref t);
		}
		if (World == null)
		{
			return;
		}
		if (Enabled)
		{
			IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
			if (!UseWholeBodyBroadPhase)
			{
				fixture.CreateProxies(broadPhase, ref _xf);
			}
			else
			{
				broadPhase.SetCategories(_proxyId, FixtureTree.RootCategories);
				broadPhase.SetCollidesWith(_proxyId, FixtureTree.RootCollidesWith);
			}
			Synchronize();
		}
		World._worldHasNewFixture = true;
		if (World.FixtureAdded != null)
		{
			World.FixtureAdded(World, this, fixture);
		}
	}

	/// <summary>
	/// Destroy a fixture. This removes the fixture from the broad-phase and
	/// destroys all contacts associated with this fixture. This will
	/// automatically adjust the mass of the body if the body is dynamic and the
	/// fixture has positive density.
	/// All fixtures attached to a body are implicitly destroyed when the body is destroyed.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="fixture">The fixture to be removed.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public virtual void Remove(Fixture fixture)
	{
		if (World != null && World.IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		if (fixture == null)
		{
			throw new ArgumentNullException("fixture");
		}
		if (fixture.Body != this)
		{
			throw new ArgumentException("You are removing a fixture that does not belong to this Body.", "fixture");
		}
		ContactEdge edge = ContactList;
		while (edge != null)
		{
			Contact c = edge.Contact;
			edge = edge.Next;
			Fixture fixtureA = c.FixtureA;
			Fixture fixtureB = c.FixtureB;
			if (fixture == fixtureA || fixture == fixtureB)
			{
				World.ContactManager.Destroy(c);
			}
		}
		if (UseWholeBodyBroadPhase)
		{
			fixture.DestroyProxies(FixtureTree);
			if (Enabled && World != null)
			{
				IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
				broadPhase.SetCategories(_proxyId, FixtureTree.RootCategories);
				broadPhase.SetCollidesWith(_proxyId, FixtureTree.RootCollidesWith);
			}
		}
		else if (Enabled && World != null)
		{
			IBroadPhase<BodyFixtureProxy> broadPhase2 = World.ContactManager.BroadPhase;
			fixture.DestroyProxies(broadPhase2);
		}
		fixture.Body = null;
		FixtureList.Remove(fixture);
		World?.FixtureRemoved?.Invoke(World, this, fixture);
		if (AutoResetMassData)
		{
			ResetMassData();
		}
	}

	/// <summary>
	/// Set the position of the body's origin and rotation.
	/// This breaks any contacts and wakes the other bodies.
	/// Manipulating a body's transform may cause non-physical behavior.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="position">The world position of the body's local origin.</param>
	/// <param name="rotation">The world rotation in radians.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void SetTransform(ref Vector2 position, float rotation)
	{
		SetTransformIgnoreContacts(ref position, rotation);
		World.ContactManager.FindNewContacts();
	}

	/// <summary>
	/// Set the position of the body's origin and rotation.
	/// This breaks any contacts and wakes the other bodies.
	/// Manipulating a body's transform may cause non-physical behavior.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="position">The world position of the body's local origin.</param>
	/// <param name="rotation">The world rotation in radians.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void SetTransform(Vector2 position, float rotation)
	{
		SetTransform(ref position, rotation);
	}

	/// <summary>
	/// For teleporting a body without considering new contacts immediately.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="position">The position.</param>
	/// <param name="angle">The angle.</param>
	/// <exception cref="T:System.InvalidOperationException">Thrown when the world is Locked/Stepping.</exception>
	public void SetTransformIgnoreContacts(ref Vector2 position, float angle)
	{
		if (World.IsLocked)
		{
			throw new InvalidOperationException("The World is locked.");
		}
		_xf.q.Phase = angle;
		_xf.p = position;
		_sweep.C = Transform.Multiply(ref _sweep.LocalCenter, ref _xf);
		_sweep.A = angle;
		_sweep.C0 = _sweep.C;
		_sweep.A0 = angle;
		if (UseWholeBodyBroadPhase)
		{
			SynchronizeBodyProxy(ref _xf, ref _xf);
			return;
		}
		IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].Synchronize(broadPhase, ref _xf, ref _xf);
		}
	}

	/// <summary>
	/// Get the body transform for the body's origin.
	/// </summary>
	public Transform GetTransform()
	{
		return _xf;
	}

	/// <summary>
	/// Get the body transform for the body's origin.
	/// </summary>
	/// <param name="transform">The transform of the body's origin.</param>
	public void GetTransform(out Transform transform)
	{
		transform = _xf;
	}

	/// <summary>
	/// Apply a force at a world point. If the force is not
	/// applied at the center of mass, it will generate a torque and
	/// affect the angular velocity. This wakes up the body.
	/// </summary>
	/// <param name="force">The world force vector, usually in Newtons (N).</param>
	/// <param name="point">The world position of the point of application.</param>
	public void ApplyForce(Vector2 force, Vector2 point)
	{
		ApplyForce(ref force, ref point);
	}

	/// <summary>
	/// Applies a force at the center of mass.
	/// </summary>
	/// <param name="force">The force.</param>
	public void ApplyForce(ref Vector2 force)
	{
		ApplyForce(ref force, ref _xf.p);
	}

	/// <summary>
	/// Applies a force at the center of mass.
	/// </summary>
	/// <param name="force">The force.</param>
	public void ApplyForce(Vector2 force)
	{
		ApplyForce(ref force, ref _xf.p);
	}

	/// <summary>
	/// Apply a force at a world point. If the force is not
	/// applied at the center of mass, it will generate a torque and
	/// affect the angular velocity. This wakes up the body.
	/// </summary>
	/// <param name="force">The world force vector, usually in Newtons (N).</param>
	/// <param name="point">The world position of the point of application.</param>
	public void ApplyForce(ref Vector2 force, ref Vector2 point)
	{
		if (_bodyType == BodyType.Dynamic)
		{
			if (!Awake)
			{
				Awake = true;
			}
			_force += force;
			_torque += (point.X - _sweep.C.X) * force.Y - (point.Y - _sweep.C.Y) * force.X;
		}
	}

	/// <summary>
	/// Apply a torque. This affects the angular velocity
	/// without affecting the linear velocity of the center of mass.
	/// This wakes up the body.
	/// </summary>
	/// <param name="torque">The torque about the z-axis (out of the screen), usually in N-m.</param>
	public void ApplyTorque(float torque)
	{
		if (_bodyType == BodyType.Dynamic)
		{
			if (!Awake)
			{
				Awake = true;
			}
			_torque += torque;
		}
	}

	/// <summary>
	/// Apply an impulse at a point. This immediately modifies the velocity.
	/// This wakes up the body.
	/// </summary>
	/// <param name="impulse">The world impulse vector, usually in N-seconds or kg-m/s.</param>
	public void ApplyLinearImpulse(Vector2 impulse)
	{
		ApplyLinearImpulse(ref impulse);
	}

	/// <summary>
	/// Apply an impulse at a point. This immediately modifies the velocity.
	/// It also modifies the angular velocity if the point of application
	/// is not at the center of mass.
	/// This wakes up the body.
	/// </summary>
	/// <param name="impulse">The world impulse vector, usually in N-seconds or kg-m/s.</param>
	/// <param name="point">The world position of the point of application.</param>
	public void ApplyLinearImpulse(Vector2 impulse, Vector2 point)
	{
		ApplyLinearImpulse(ref impulse, ref point);
	}

	/// <summary>
	/// Apply an impulse at a point. This immediately modifies the velocity.
	/// This wakes up the body.
	/// </summary>
	/// <param name="impulse">The world impulse vector, usually in N-seconds or kg-m/s.</param>
	public void ApplyLinearImpulse(ref Vector2 impulse)
	{
		if (_bodyType == BodyType.Dynamic)
		{
			if (!Awake)
			{
				Awake = true;
			}
			_linearVelocity += _invMass * impulse;
		}
	}

	/// <summary>
	/// Apply an impulse at a point. This immediately modifies the velocity.
	/// It also modifies the angular velocity if the point of application
	/// is not at the center of mass.
	/// This wakes up the body.
	/// </summary>
	/// <param name="impulse">The world impulse vector, usually in N-seconds or kg-m/s.</param>
	/// <param name="point">The world position of the point of application.</param>
	public void ApplyLinearImpulse(ref Vector2 impulse, ref Vector2 point)
	{
		if (_bodyType == BodyType.Dynamic)
		{
			if (!Awake)
			{
				Awake = true;
			}
			_linearVelocity += _invMass * impulse;
			_angularVelocity += _invI * ((point.X - _sweep.C.X) * impulse.Y - (point.Y - _sweep.C.Y) * impulse.X);
		}
	}

	/// <summary>
	/// Apply an angular impulse.
	/// </summary>
	/// <param name="impulse">The angular impulse in units of kg*m*m/s.</param>
	public void ApplyAngularImpulse(float impulse)
	{
		if (_bodyType == BodyType.Dynamic)
		{
			if (!Awake)
			{
				Awake = true;
			}
			_angularVelocity += _invI * impulse;
		}
	}

	/// <summary>
	/// This resets the mass properties to the sum of the mass properties of the fixtures.
	/// This normally does not need to be called unless you called SetMassData to override
	/// the mass and you later want to reset the mass.
	/// </summary>
	public void ResetMassData(float massFactor = 1f, float inertiaFactor = 1f)
	{
		_mass = 0f;
		_invMass = 0f;
		_inertia = 0f;
		_invI = 0f;
		_sweep.LocalCenter = Vector2.Zero;
		if (BodyType == BodyType.Kinematic)
		{
			_sweep.C0 = _xf.p;
			_sweep.C = _xf.p;
			_sweep.A0 = _sweep.A;
			return;
		}
		Vector2 localCenter = Vector2.Zero;
		foreach (Fixture f in FixtureList)
		{
			if (f.Shape._density != 0f)
			{
				MassData massData = f.Shape.MassData;
				_mass += massData.Mass;
				localCenter += massData.Mass * massData.Centroid;
				_inertia += massData.Inertia;
			}
		}
		if (BodyType == BodyType.Static)
		{
			_sweep.C0 = (_sweep.C = _xf.p);
			return;
		}
		if (_mass > 0f)
		{
			_mass *= massFactor;
			_invMass = 1f / _mass;
			localCenter.X /= _mass;
			localCenter.Y /= _mass;
		}
		else
		{
			_mass = 1f;
			_invMass = 1f;
		}
		if (_inertia > 0f && !_fixedRotation)
		{
			_inertia -= _mass * Vector2.Dot(localCenter, localCenter);
			_inertia *= inertiaFactor;
			_invI = 1f / _inertia;
		}
		else
		{
			_inertia = 0f;
			_invI = 0f;
		}
		Vector2 oldCenter = _sweep.C;
		_sweep.LocalCenter = localCenter;
		_sweep.C0 = (_sweep.C = Transform.Multiply(ref _sweep.LocalCenter, ref _xf));
		Vector2 a = _sweep.C - oldCenter;
		_linearVelocity += new Vector2((0f - _angularVelocity) * a.Y, _angularVelocity * a.X);
	}

	/// <summary>
	/// Get the world coordinates of a point given the local coordinates.
	/// </summary>
	/// <param name="localPoint">A point on the body measured relative the body's origin.</param>
	/// <returns>The same point expressed in world coordinates.</returns>
	public Vector2 GetWorldPoint(ref Vector2 localPoint)
	{
		return Transform.Multiply(ref localPoint, ref _xf);
	}

	/// <summary>
	/// Get the world coordinates of a point given the local coordinates.
	/// </summary>
	/// <param name="localPoint">A point on the body measured relative the body's origin.</param>
	/// <returns>The same point expressed in world coordinates.</returns>
	public Vector2 GetWorldPoint(Vector2 localPoint)
	{
		return GetWorldPoint(ref localPoint);
	}

	/// <summary>
	/// Get the world coordinates of a vector given the local coordinates.
	/// Note that the vector only takes the rotation into account, not the position.
	/// </summary>
	/// <param name="localVector">A vector fixed in the body.</param>
	/// <returns>The same vector expressed in world coordinates.</returns>
	public Vector2 GetWorldVector(ref Vector2 localVector)
	{
		return Complex.Multiply(ref localVector, ref _xf.q);
	}

	/// <summary>
	/// Get the world coordinates of a vector given the local coordinates.
	/// </summary>
	/// <param name="localVector">A vector fixed in the body.</param>
	/// <returns>The same vector expressed in world coordinates.</returns>
	public Vector2 GetWorldVector(Vector2 localVector)
	{
		return GetWorldVector(ref localVector);
	}

	/// <summary>
	/// Gets a local point relative to the body's origin given a world point.
	/// Note that the vector only takes the rotation into account, not the position.
	/// </summary>
	/// <param name="worldPoint">A point in world coordinates.</param>
	/// <returns>The corresponding local point relative to the body's origin.</returns>
	public Vector2 GetLocalPoint(ref Vector2 worldPoint)
	{
		return Transform.Divide(ref worldPoint, ref _xf);
	}

	/// <summary>
	/// Gets a local point relative to the body's origin given a world point.
	/// </summary>
	/// <param name="worldPoint">A point in world coordinates.</param>
	/// <returns>The corresponding local point relative to the body's origin.</returns>
	public Vector2 GetLocalPoint(Vector2 worldPoint)
	{
		return GetLocalPoint(ref worldPoint);
	}

	/// <summary>
	/// Gets a local vector given a world vector.
	/// Note that the vector only takes the rotation into account, not the position.
	/// </summary>
	/// <param name="worldVector">A vector in world coordinates.</param>
	/// <returns>The corresponding local vector.</returns>
	public Vector2 GetLocalVector(ref Vector2 worldVector)
	{
		return Complex.Divide(ref worldVector, ref _xf.q);
	}

	/// <summary>
	/// Gets a local vector given a world vector.
	/// Note that the vector only takes the rotation into account, not the position.
	/// </summary>
	/// <param name="worldVector">A vector in world coordinates.</param>
	/// <returns>The corresponding local vector.</returns>
	public Vector2 GetLocalVector(Vector2 worldVector)
	{
		return GetLocalVector(ref worldVector);
	}

	/// <summary>
	/// Get the world linear velocity of a world point attached to this body.
	/// </summary>
	/// <param name="worldPoint">A point in world coordinates.</param>
	/// <returns>The world velocity of a point.</returns>
	public Vector2 GetLinearVelocityFromWorldPoint(Vector2 worldPoint)
	{
		return GetLinearVelocityFromWorldPoint(ref worldPoint);
	}

	/// <summary>
	/// Get the world linear velocity of a world point attached to this body.
	/// </summary>
	/// <param name="worldPoint">A point in world coordinates.</param>
	/// <returns>The world velocity of a point.</returns>
	public Vector2 GetLinearVelocityFromWorldPoint(ref Vector2 worldPoint)
	{
		return _linearVelocity + new Vector2((0f - _angularVelocity) * (worldPoint.Y - _sweep.C.Y), _angularVelocity * (worldPoint.X - _sweep.C.X));
	}

	/// <summary>
	/// Get the world velocity of a local point.
	/// </summary>
	/// <param name="localPoint">A point in local coordinates.</param>
	/// <returns>The world velocity of a point.</returns>
	public Vector2 GetLinearVelocityFromLocalPoint(Vector2 localPoint)
	{
		return GetLinearVelocityFromLocalPoint(ref localPoint);
	}

	/// <summary>
	/// Get the world velocity of a local point.
	/// </summary>
	/// <param name="localPoint">A point in local coordinates.</param>
	/// <returns>The world velocity of a point.</returns>
	public Vector2 GetLinearVelocityFromLocalPoint(ref Vector2 localPoint)
	{
		return GetLinearVelocityFromWorldPoint(GetWorldPoint(ref localPoint));
	}

	internal void Synchronize()
	{
		Transform xf1 = new Transform(Vector2.Zero, _sweep.A0);
		xf1.p = _sweep.C0 - Complex.Multiply(ref _sweep.LocalCenter, ref xf1.q);
		if (UseWholeBodyBroadPhase)
		{
			SynchronizeBodyProxy(ref xf1, ref _xf);
			return;
		}
		IBroadPhase<BodyFixtureProxy> broadPhase = World.ContactManager.BroadPhase;
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].Synchronize(broadPhase, ref xf1, ref _xf);
		}
	}

	private void SynchronizeBodyProxy(ref Transform transform1, ref Transform transform2)
	{
		AABB aabb1 = FixtureTree.RootAABB;
		AABB aabb2 = aabb1;
		AABB.Transform(ref transform1, ref aabb1);
		AABB.Transform(ref transform2, ref aabb2);
		aabb1.Combine(ref aabb2);
		Transform.Divide(ref transform1, ref transform2, out _displacement);
		_world.ContactManager.BroadPhase.MoveProxy(_proxyId, ref aabb1, _displacement.p);
	}

	internal void SynchronizeTransform()
	{
		_xf.q.Phase = _sweep.A;
		_xf.p = _sweep.C - Complex.Multiply(ref _sweep.LocalCenter, ref _xf.q);
	}

	/// <summary>
	/// This is used to prevent connected bodies from colliding.
	/// It may lie, depending on the collideConnected flag.
	/// </summary>
	/// <param name="other">The other body.</param>
	/// <returns></returns>
	internal bool ShouldCollide(Body other)
	{
		if (_bodyType != BodyType.Dynamic && other._bodyType != BodyType.Dynamic)
		{
			return false;
		}
		for (JointEdge jn = JointList; jn != null; jn = jn.Next)
		{
			if (jn.Other == other && !jn.Joint.CollideConnected)
			{
				return false;
			}
		}
		return true;
	}

	internal void Advance(float alpha)
	{
		_sweep.Advance(alpha);
		_sweep.C = _sweep.C0;
		_sweep.A = _sweep.A0;
		_xf.q.Phase = _sweep.A;
		_xf.p = _sweep.C - Complex.Multiply(ref _sweep.LocalCenter, ref _xf.q);
	}

	/// <summary>
	/// Set restitution on all fixtures.
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	/// <param name="restitution"></param>
	public void SetRestitution(float restitution)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].Restitution = restitution;
		}
	}

	/// <summary>
	/// Set friction on all fixtures.
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	/// <param name="friction"></param>
	public void SetFriction(float friction)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].Friction = friction;
		}
	}

	/// <summary>
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	public void SetCollisionCategories(Category category)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].CollisionCategories = category;
		}
	}

	/// <summary>
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	public void SetCollidesWith(Category category)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].CollidesWith = category;
		}
	}

	/// <summary>
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	public void SetCollisionGroup(short collisionGroup)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].CollisionGroup = collisionGroup;
		}
	}

	/// <summary>
	/// Warning: This method applies the value on existing Fixtures. It's not a property of Body.
	/// </summary>
	public void SetIsSensor(bool isSensor)
	{
		for (int i = 0; i < FixtureList.Count; i++)
		{
			FixtureList[i].IsSensor = isSensor;
		}
	}

	/// <summary>
	/// Makes a clone of the body. Fixtures and therefore shapes are not included.
	/// Use DeepClone() to clone the body, as well as fixtures and shapes.
	/// </summary>
	/// <param name="world"></param>
	/// <returns></returns>
	public Body Clone(World? world = null)
	{
		world = world ?? World;
		Body body = world.CreateBody(Position, Rotation);
		body._bodyType = _bodyType;
		body._linearVelocity = _linearVelocity;
		body._angularVelocity = _angularVelocity;
		body.UserData = UserData;
		body._enabled = _enabled;
		body._fixedRotation = _fixedRotation;
		body._sleepingAllowed = _sleepingAllowed;
		body.LinearDragSolver = LinearDragSolver;
		body.AngularDragSolver = AngularDragSolver;
		body._awake = _awake;
		body.IsBullet = IsBullet;
		body.IgnoreCCD = IgnoreCCD;
		body.IgnoreGravity = IgnoreGravity;
		body._torque = _torque;
		return body;
	}

	/// <summary>
	/// Clones the body and all attached fixtures and shapes. Simply said, it makes a complete copy of the body.
	/// </summary>
	/// <param name="world"></param>
	/// <returns></returns>
	public Body DeepClone(World? world = null)
	{
		Body body = Clone(world ?? World);
		int count = FixtureList.Count;
		for (int i = 0; i < count; i++)
		{
			FixtureList[i].CloneOnto(body);
		}
		return body;
	}

	/// <summary>
	/// Creates a fixture and attach it to this body.
	/// If the density is non-zero, this function automatically updates the mass of the body.
	/// Contacts are not created until the next time step.
	/// Warning: This method is locked during callbacks.
	/// </summary>
	/// <param name="shape">The shape.</param>
	/// <returns></returns>
	public virtual Fixture CreateFixture(Shape shape)
	{
		Fixture fixture = new Fixture(shape);
		Add(fixture);
		return fixture;
	}

	public Fixture CreateEdge(Vector2 start, Vector2 end)
	{
		EdgeShape edgeShape = new EdgeShape(start, end);
		return CreateFixture(edgeShape);
	}

	public Fixture CreateChainShape(Vertices vertices)
	{
		ChainShape shape = new ChainShape(vertices);
		return CreateFixture(shape);
	}

	public Fixture CreateLoopShape(Vertices vertices)
	{
		ChainShape shape = new ChainShape(vertices, createLoop: true);
		return CreateFixture(shape);
	}

	public Fixture CreateRectangle(float width, float height, float density, Vector2 offset)
	{
		Vertices rectangleVertices = PolygonTools.CreateRectangle(width / 2f, height / 2f);
		rectangleVertices.Translate(ref offset);
		PolygonShape rectangleShape = new PolygonShape(rectangleVertices, density);
		return CreateFixture(rectangleShape);
	}

	public Fixture CreateCircle(float radius, float density)
	{
		if (radius <= 0f)
		{
			throw new ArgumentOutOfRangeException("radius", "Radius must be more than 0 meters");
		}
		CircleShape circleShape = new CircleShape(radius, density);
		return CreateFixture(circleShape);
	}

	public Fixture CreateCircle(float radius, float density, Vector2 offset)
	{
		if (radius <= 0f)
		{
			throw new ArgumentOutOfRangeException("radius", "Radius must be more than 0 meters");
		}
		CircleShape circleShape = new CircleShape(radius, density);
		circleShape.Position = offset;
		return CreateFixture(circleShape);
	}

	public Fixture CreatePolygon(Vertices vertices, float density)
	{
		if (vertices.Count <= 1)
		{
			throw new ArgumentOutOfRangeException("vertices", "Too few points to be a polygon");
		}
		PolygonShape polygon = new PolygonShape(vertices, density);
		return CreateFixture(polygon);
	}

	public Fixture CreateEllipse(float xRadius, float yRadius, int edges, float density)
	{
		if (xRadius <= 0f)
		{
			throw new ArgumentOutOfRangeException("xRadius", "X-radius must be more than 0");
		}
		if (yRadius <= 0f)
		{
			throw new ArgumentOutOfRangeException("yRadius", "Y-radius must be more than 0");
		}
		Vertices ellipseVertices = PolygonTools.CreateEllipse(xRadius, yRadius, edges);
		PolygonShape polygonShape = new PolygonShape(ellipseVertices, density);
		return CreateFixture(polygonShape);
	}

	public List<Fixture> CreateCompoundPolygon(List<Vertices> list, float density)
	{
		List<Fixture> res = new List<Fixture>(list.Count);
		foreach (Vertices vertices in list)
		{
			if (vertices.Count == 2)
			{
				EdgeShape shape = new EdgeShape(vertices[0], vertices[1]);
				res.Add(CreateFixture(shape));
			}
			else
			{
				PolygonShape shape2 = new PolygonShape(vertices, density);
				res.Add(CreateFixture(shape2));
			}
		}
		return res;
	}

	public Fixture CreateLineArc(float radians, int sides, float radius, bool closed)
	{
		Vertices arc = PolygonTools.CreateArc(radians, sides, radius);
		arc.Rotate(((float)Math.PI - radians) / 2f);
		if (!closed)
		{
			return CreateChainShape(arc);
		}
		return CreateLoopShape(arc);
	}

	public List<Fixture> CreateSolidArc(float density, float radians, int sides, float radius)
	{
		Vertices arc = PolygonTools.CreateArc(radians, sides, radius);
		arc.Rotate(((float)Math.PI - radians) / 2f);
		arc.Add(arc[0]);
		List<Vertices> triangles = Triangulate.ConvexPartition(arc, TriangulationAlgorithm.Earclip);
		return CreateCompoundPolygon(triangles, density);
	}
}
