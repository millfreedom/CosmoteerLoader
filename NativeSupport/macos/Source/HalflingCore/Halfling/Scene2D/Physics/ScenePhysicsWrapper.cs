using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Timing;

namespace Halfling.Scene2D.Physics;

/// <summary>
/// A simple wrapper around a FarseerPhysics.Dynamics.Body object.
/// Any changes to the Body's location/orientation or the attached node's local location/orientation will be propagated to the other.
/// The Body's Enabled property will be modified as this component is enabled and disabled.
/// </summary>
public class ScenePhysicsWrapper : SceneComponent
{
	/// <summary>
	/// Called to create the physics Body when appropriate.
	/// </summary>
	public delegate Body BodyCreator(ScenePhysicsWrapper wrapper, Halfling.Geometry.Vector2 pos, Direction rot);

	private static readonly SparseEventKey E_CREATING_BODY = new SparseEventKey();

	private static readonly SparseEventKey E_CREATED_BODY = new SparseEventKey();

	private static readonly SparseEventKey E_DESTROYING_BODY = new SparseEventKey();

	private static readonly SparseEventKey E_DESTROYED_BODY = new SparseEventKey();

	private static readonly SparseEventKey E_BODY_AWAKE = new SparseEventKey();

	private static readonly SparseEventKey E_BODY_ASLEEP = new SparseEventKey();

	private readonly BodyCreator? _createBody;

	private bool _updating;

	private Halfling.Geometry.Vector2 _startLoc;

	private Halfling.Geometry.Vector2 _endLoc;

	private Direction _startRot;

	private Direction _endRot;

	private Halfling.Geometry.Vector2 _storedLocation;

	private Direction _storedRotation;

	private Halfling.Geometry.Vector2 _storedLinearVelocity;

	private Angle _storedAngularVelocity;

	private Halfling.Geometry.Vector2 _storedLinearDragBasisVelocity;

	private float _storedAngularDragBasisVelocity;

	/// <summary>
	/// Gets the FarseerPhysics.Dynamics.Body object wrapped by this body wrapper component.
	/// </summary>
	public Body? Body
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			bool wasAwake = field?.Awake ?? false;
			if (field != null)
			{
				field.OnAwakeChanged -= OnAwakeChanged;
			}
			field = value;
			if (value != null)
			{
				value.OnAwakeChanged += OnAwakeChanged;
			}
			bool isAwake = value?.Awake ?? false;
			if (isAwake != wasAwake)
			{
				FixedUpdatingEnabled = value?.Awake ?? false;
				if (isAwake)
				{
					_events.Get<EventHandler<EventArgs>>(E_BODY_AWAKE)?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					_events.Get<EventHandler<EventArgs>>(E_BODY_ASLEEP)?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the position of the node is interpolated between fixed updates.
	/// The default is false.
	/// </summary>
	public bool Interpolate
	{
		get;
		set
		{
			field = value;
			if (value && (_startLoc != _endLoc || _startRot != _endRot))
			{
				UpdatingEnabled = true;
			}
			else
			{
				UpdatingEnabled = false;
			}
		}
	}

	/// <summary>
	/// The object's linear velocity magnitude will be capped at this number.
	/// The default is float.PositiveInfinity.
	/// </summary>
	public float MaxAbsLinearVelocity { get; set; } = float.PositiveInfinity;

	/// <summary>
	/// The object's angular velocity magnitude will be capped at this number.
	/// The default is float.PositiveInfinity.
	/// </summary>
	public float MaxAbsAngularVelocity { get; set; } = float.PositiveInfinity;

	/// <summary>
	/// Gets or sets the current or initial location of the FarseerPhysics.Dynamics.Body.
	/// </summary>
	public Halfling.Geometry.Vector2 Location
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Body != null)
			{
				return Body.Position;
			}
			return _storedLocation;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (Body != null)
			{
				Body.Position = value;
			}
			else
			{
				_storedLocation = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the current or initial rotation of the FarseerPhysics.Dynamics.Body.
	/// </summary>
	public Direction Rotation
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Body != null)
			{
				return (Direction)Body.Rotation;
			}
			return _storedRotation;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (Body != null)
			{
				Body.Rotation = value;
			}
			else
			{
				_storedRotation = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the current or initial linear velocity of the FarseerPhysics.Dynamics.Body.
	/// </summary>
	public Halfling.Geometry.Vector2 LinearVelocity
	{
		get
		{
			if (Body != null)
			{
				return Body.LinearVelocity;
			}
			return _storedLinearVelocity;
		}
		set
		{
			if (Body != null)
			{
				Body.LinearVelocity = value;
			}
			else
			{
				_storedLinearVelocity = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the current or initial angular velocity of the FarseerPhysics.Dynamics.Body.
	/// </summary>
	public Angle AngularVelocity
	{
		get
		{
			if (Body != null)
			{
				return Body.AngularVelocity;
			}
			return _storedAngularVelocity;
		}
		set
		{
			if (Body != null)
			{
				Body.AngularVelocity = value;
			}
			else
			{
				_storedAngularVelocity = value;
			}
		}
	}

	public Halfling.Geometry.Vector2 LinearDragBasisVelocity
	{
		get
		{
			return Body?.LinearDragSolver?.BasisVelocity ?? ((System.Numerics.Vector2)_storedLinearDragBasisVelocity);
		}
		set
		{
			ILinearDragSolver lds = Body?.LinearDragSolver;
			if (lds != null)
			{
				lds.BasisVelocity = value;
			}
			else
			{
				_storedLinearDragBasisVelocity = value;
			}
		}
	}

	public float AngularDragBasisVelocity
	{
		get
		{
			return Body?.AngularDragSolver?.BasisVelocity ?? _storedAngularDragBasisVelocity;
		}
		set
		{
			IAngularDragSolver ads = Body?.AngularDragSolver;
			if (ads != null)
			{
				ads.BasisVelocity = value;
			}
			else
			{
				_storedAngularDragBasisVelocity = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which this component is updated.
	/// </summary>
	public new int UpdateBucket
	{
		get
		{
			return base.UpdateBucket;
		}
		set
		{
			base.UpdateBucket = value;
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which this component is updated at a fixed interval.
	/// </summary>
	public new int FixedUpdateBucket
	{
		get
		{
			return base.FixedUpdateBucket;
		}
		set
		{
			base.FixedUpdateBucket = value;
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object is about to be created.
	/// </summary>
	public event EventHandler<EventArgs>? CreatingBody
	{
		add
		{
			_events.Add(E_CREATING_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_CREATING_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object has been created.
	/// </summary>
	public event EventHandler<EventArgs>? CreatedBody
	{
		add
		{
			_events.Add(E_CREATED_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_CREATED_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object is about to be destroyed.
	/// </summary>
	public event EventHandler<EventArgs>? DestroyingBody
	{
		add
		{
			_events.Add(E_DESTROYING_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DESTROYING_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object has been destroyed.
	/// </summary>
	public event EventHandler<EventArgs>? DestroyedBody
	{
		add
		{
			_events.Add(E_DESTROYED_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DESTROYED_BODY, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object has been awakened.
	/// </summary>
	public event EventHandler<EventArgs>? BodyAwake
	{
		add
		{
			_events.Add(E_BODY_AWAKE, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BODY_AWAKE, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the FarseerPhysics.Dynamics.Body object has been slept.
	/// </summary>
	public event EventHandler<EventArgs>? BodyAsleep
	{
		add
		{
			_events.Add(E_BODY_ASLEEP, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BODY_ASLEEP, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Creates a new physics wrapper component that wraps the specified FarseerPhysics.Dynamics.Body object.
	/// </summary>
	public ScenePhysicsWrapper(Body body)
	{
		if (body == null)
		{
			throw new ArgumentNullException("body");
		}
		Interpolate = false;
		FixedUpdatingEnabled = false;
		Body = body;
	}

	/// <summary>
	/// Creates a new physics wrapper component that wraps a FarseerPhysics.Dynamics.Body object create by the specified delegate.
	/// The delegate will be called when it is necessary to create the body, such as when this component becomes enabled.
	/// When this component is disabled, the created body will be destroyed.
	/// </summary>
	public ScenePhysicsWrapper(BodyCreator createBody)
	{
		if (createBody == null)
		{
			throw new ArgumentNullException("createBody");
		}
		Interpolate = false;
		FixedUpdatingEnabled = false;
		_createBody = createBody;
	}

	/// <summary>
	/// Sets the location and rotation from which the node's transform will be interpolated towards the physics body's location and rotation.
	/// </summary>
	/// <param name="fromLoc">The location from which to interpolate towards the physics body's current location.</param>
	/// <param name="fromRot">The rotation from which to interpolate towards the physics body's current rotation.</param>
	public void SetInterpolatingFrom(Halfling.Geometry.Vector2 fromLoc, Direction fromRot)
	{
		_startLoc = fromLoc;
		_endLoc = Location;
		_startRot = fromRot;
		_endRot = Rotation;
	}

	/// <summary>
	/// Copies the interpolation state from the specified other ScenePhysicsWrapper.
	/// </summary>
	public void CopyInterpolationFrom(ScenePhysicsWrapper other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		_startLoc = other._startLoc;
		_endLoc = other._endLoc;
		_startRot = other._startRot;
		_endRot = other._endRot;
	}

	/// <summary>
	/// Transforms the specified point from physics-body-relative coordinates to world coordinates.
	/// </summary>
	public Halfling.Geometry.Vector2 TransformPointToWorld(Halfling.Geometry.Vector2 point)
	{
		return point.RotateAroundOrigin(Rotation) + Location;
	}

	/// <summary>
	/// Transforms the specified point from world coordinates to physics-body-relative coordinates.
	/// </summary>
	public Halfling.Geometry.Vector2 TransformPointFromWorld(Halfling.Geometry.Vector2 point)
	{
		return (point - Location).RotateAroundOrigin(0f - (float)Rotation);
	}

	/// <summary>
	/// Transforms the specified shape from physics-body-relative coordinates to world coordinates.
	/// </summary>
	public T TransformShapeToWorld<T>(T shape) where T : IShape
	{
		return (Matrix.Translation(Location) * Matrix.RotationZ(Rotation)).TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified shape from world coordinates to physics-body-relative coordinates.
	/// </summary>
	public T TransformShapeFromWorld<T>(T shape) where T : IShape
	{
		return (Matrix.RotationZ(0f - (float)Rotation) * Matrix.Translation(-Location)).TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified vector from physics-body-relative coordinates to world coordinates.
	/// This method is different than TransformPointToWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Halfling.Geometry.Vector2 TransformVectorToWorld(Halfling.Geometry.Vector2 vector)
	{
		return vector.RotateAroundOrigin(Rotation);
	}

	/// <summary>
	/// Transforms the specified vector from world coordinates to physics-body-relative coordinates.
	/// This method is different than TransformPointFromWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Halfling.Geometry.Vector2 TransformVectorFromWorld(Halfling.Geometry.Vector2 vector)
	{
		return vector.RotateAroundOrigin(0f - (float)Rotation);
	}

	/// <summary>
	/// Transforms the specified rotation from physics-body-relative angles to world angles.
	/// </summary>
	public Direction TransformRotationToWorld(Direction rotation)
	{
		return rotation + (float)Rotation;
	}

	/// <summary>
	/// Transforms the specified rotation from world angles to physics-body-relative angles.
	/// </summary>
	public Direction TransformRotationFromWorld(Direction rotation)
	{
		return rotation - (float)Rotation;
	}

	/// <summary>
	/// Solves the linear velocity for this physics node using its current state.
	/// </summary>
	public Halfling.Geometry.Vector2 SolveLinearVelocity()
	{
		return CapLinearVelocity((Body == null) ? LinearVelocity : ((Halfling.Geometry.Vector2)Island.SolveLinearVelocity(RootNode.FixedUpdater.Interval, RootNode.PhysicsWorld.Gravity, Body)));
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (Body != null)
		{
			_updating = true;
			float t = RootNode.FixedUpdater.TValue;
			Direction rot = Direction.Lerp(_startRot, _endRot, t);
			Halfling.Geometry.Vector2 loc = Halfling.Geometry.Vector2.Lerp(_startLoc + ((Halfling.Geometry.Vector2)Body.LocalCenter).RotateAroundOrigin(_startRot), _endLoc + ((Halfling.Geometry.Vector2)Body.LocalCenter).RotateAroundOrigin(_endRot), t) - ((Halfling.Geometry.Vector2)Body.LocalCenter).RotateAroundOrigin(rot);
			Node.SetTransform(loc, rot);
			_updating = false;
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Body.LinearVelocity = CapLinearVelocity(Body.LinearVelocity);
		if (Mathx.Abs(Body.AngularVelocity) > MaxAbsAngularVelocity)
		{
			Body.AngularVelocity = (float)Mathx.Sign(Body.AngularVelocity) * MaxAbsAngularVelocity;
		}
		if (Interpolate)
		{
			SetInterpolatingFrom(_endLoc, _endRot);
			UpdatingEnabled = _startLoc != _endLoc || _startRot != _endRot;
			return;
		}
		_updating = true;
		Node.Location = Body.Position;
		Node.Rotation = (Direction)Body.Rotation;
		_updating = false;
		SetInterpolatingFrom(Body.Position, (Direction)Body.Rotation);
	}

	private Halfling.Geometry.Vector2 CapLinearVelocity(System.Numerics.Vector2 linearVelocity)
	{
		if (linearVelocity.LengthSquared() > MaxAbsLinearVelocity * MaxAbsLinearVelocity)
		{
			linearVelocity = ((Halfling.Geometry.Vector2)linearVelocity).Normalize() * MaxAbsLinearVelocity;
		}
		return linearVelocity;
	}

	/// <summary>
	/// Called when the physics body wakes up or goes to sleep.
	/// </summary>
	private void OnAwakeChanged(World sender, Body body)
	{
		FixedUpdatingEnabled = body.Awake;
		if (body.Awake)
		{
			_events.Get<EventHandler<EventArgs>>(E_BODY_AWAKE)?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			_events.Get<EventHandler<EventArgs>>(E_BODY_ASLEEP)?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been attached to a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(SceneNode node)
	{
		Node.LocalTransformChanged += OnLocalTransformChanged;
		OnLocalTransformChanged(null, null);
	}

	/// <summary>
	/// Called when this SceneComponent is about to be detached from a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(SceneNode node)
	{
		Node.LocalTransformChanged -= OnLocalTransformChanged;
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (_createBody == null)
		{
			Body.Enabled = true;
			return;
		}
		_events.Get<EventHandler<EventArgs>>(E_CREATING_BODY)?.Invoke(this, EventArgs.Empty);
		Body = _createBody(this, _storedLocation, _storedRotation);
		Body.LinearVelocity = _storedLinearVelocity;
		Body.AngularVelocity = _storedAngularVelocity;
		ILinearDragSolver lds = Body.LinearDragSolver;
		if (lds != null)
		{
			lds.BasisVelocity = _storedLinearDragBasisVelocity;
		}
		IAngularDragSolver ads = Body.AngularDragSolver;
		if (ads != null)
		{
			ads.BasisVelocity = _storedAngularDragBasisVelocity;
		}
		_events.Get<EventHandler<EventArgs>>(E_CREATED_BODY)?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (_createBody == null)
		{
			Body.Enabled = false;
			return;
		}
		_events.Get<EventHandler<EventArgs>>(E_DESTROYING_BODY)?.Invoke(this, EventArgs.Empty);
		_storedLocation = Body.Position;
		_storedRotation = (Direction)Body.Rotation;
		_storedLinearVelocity = Body.LinearVelocity;
		_storedAngularVelocity = Body.AngularVelocity;
		ILinearDragSolver lds = Body.LinearDragSolver;
		if (lds != null)
		{
			_storedLinearDragBasisVelocity = lds.BasisVelocity;
		}
		IAngularDragSolver ads = Body.AngularDragSolver;
		if (ads != null)
		{
			_storedAngularDragBasisVelocity = ads.BasisVelocity;
		}
		RootNode.PhysicsWorld.RemoveAsync(Body);
		Body = null;
		_events.Get<EventHandler<EventArgs>>(E_DESTROYED_BODY)?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the node's local transform has changed.
	/// </summary>
	private void OnLocalTransformChanged(object? sender, EventArgs? e)
	{
		if (!_updating)
		{
			if (Body != null)
			{
				Body.Position = Node.Location;
				Body.Rotation = Node.Rotation;
			}
			else
			{
				_storedLocation = Node.Location;
				_storedRotation = Node.Rotation;
			}
			_startLoc = Node.Location;
			_endLoc = Node.Location;
			_startRot = Node.Rotation;
			_endRot = Node.Rotation;
		}
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		if (_createBody != null)
		{
			return new ScenePhysicsWrapper(_createBody)
			{
				Interpolate = Interpolate,
				MaxAbsLinearVelocity = MaxAbsLinearVelocity,
				MaxAbsAngularVelocity = MaxAbsAngularVelocity
			};
		}
		return new ScenePhysicsWrapper(Body.DeepClone())
		{
			Interpolate = Interpolate,
			MaxAbsLinearVelocity = MaxAbsLinearVelocity,
			MaxAbsAngularVelocity = MaxAbsAngularVelocity
		};
	}
}
