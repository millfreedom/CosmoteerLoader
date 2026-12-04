using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Geometry;
using Halfling.Performance;

namespace Halfling.Scene2D.Collision;

/// <summary>
/// A component that invokes events when its shape collides with a SceneCollidee's shape.
/// </summary>
public class SceneCollider : SceneComponent
{
	private static readonly SparseEventKey E_COLLISION_ENTERED = new SparseEventKey();

	private static readonly SparseEventKey E_COLLISION_CONTINUED = new SparseEventKey();

	private static readonly SparseEventKey E_COLLISION_LEFT = new SparseEventKey();

	private IBounded2DShape? _transformedShape;

	private readonly HashSet<SceneCollidee> _prevCollisions = new HashSet<SceneCollidee>();

	private readonly HashSet<SceneCollidee> _marked = new HashSet<SceneCollidee>();

	private IShape p_shape = new RotRect(-1f, -1f, 2f, 2f, Direction.Zero);

	/// <summary>
	/// Gets or sets the shape of this collidee.
	/// </summary>
	public IShape Shape
	{
		get
		{
			return p_shape;
		}
		[MemberNotNull("p_shape")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (!value.Equals(p_shape))
			{
				p_shape = value;
				OnTransformOrShapeChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets the collision mask value used to determine whether this collider can collide with a collidee.
	/// </summary>
	public uint CollisionMask { get; set; }

	/// <summary>
	/// Gets or sets the ordered bucket in which collisions are checked.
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
	/// Invoked when the shape of this collider has just intersected the shape of a collidee.
	/// </summary>
	public event EventHandler<CollisionEventArgs>? CollisionEntered
	{
		add
		{
			_events.Add(E_COLLISION_ENTERED, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_COLLISION_ENTERED, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the shape of this collider has continued to intersect the shape of a collidee.
	/// </summary>
	public event EventHandler<CollisionEventArgs>? CollisionContinued
	{
		add
		{
			_events.Add(E_COLLISION_CONTINUED, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_COLLISION_CONTINUED, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the shape of this collider no longer intersects the shape of a collidee.
	/// </summary>
	public event EventHandler<CollisionEventArgs>? CollisionLeft
	{
		add
		{
			_events.Add(E_COLLISION_LEFT, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_COLLISION_LEFT, value, (EventHandler<CollisionEventArgs>? cur, EventHandler<CollisionEventArgs> h) => (EventHandler<CollisionEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Creates a new collider component.
	/// </summary>
	public SceneCollider()
	{
		CollisionMask = uint.MaxValue;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		foreach (SceneCollidee collidee in _prevCollisions)
		{
			_marked.Add(collidee);
		}
		foreach (SceneCollidee collidee2 in RootNode.Collidables.FindIntersectsWith(_transformedShape, CollisionMask).GetObjects())
		{
			if (collidee2.Node != Node)
			{
				_marked.Remove(collidee2);
				if (_prevCollisions.Contains(collidee2))
				{
					_events.Get<EventHandler<CollisionEventArgs>>(E_COLLISION_CONTINUED)?.Invoke(this, new CollisionEventArgs(this, collidee2));
					continue;
				}
				_events.Get<EventHandler<CollisionEventArgs>>(E_COLLISION_ENTERED)?.Invoke(this, new CollisionEventArgs(this, collidee2));
				_prevCollisions.Add(collidee2);
			}
		}
		foreach (SceneCollidee collidee3 in _marked)
		{
			_prevCollisions.Remove(collidee3);
			_events.Get<EventHandler<CollisionEventArgs>>(E_COLLISION_LEFT)?.Invoke(this, new CollisionEventArgs(this, collidee3));
		}
		_marked.Clear();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Node.WorldTransformChanged += OnTransformOrShapeChanged;
		OnTransformOrShapeChanged(null, null);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Node.WorldTransformChanged -= OnTransformOrShapeChanged;
	}

	/// <summary>
	/// Called when the transformation matrix or shape property has changed.
	/// </summary>
	private void OnTransformOrShapeChanged(object? sender, EventArgs? e)
	{
		_transformedShape = (IBounded2DShape)Node.TransformShapeToWorld(Shape);
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		return new SceneCollider
		{
			Shape = Shape,
			CollisionMask = CollisionMask
		};
	}
}
