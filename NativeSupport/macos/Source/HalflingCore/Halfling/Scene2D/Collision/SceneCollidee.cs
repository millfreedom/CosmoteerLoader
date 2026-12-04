using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Scene2D.Collision;

/// <summary>
/// A component that may be found by collider components during collision detection.
/// </summary>
public class SceneCollidee : SceneComponent
{
	private bool _needsReAdd;

	private IBounded2DShape? _transformedShape;

	/// <summary>
	/// Gets or sets the shape of this collidee.
	/// </summary>
	public IShape Shape
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (!value.Equals(field))
			{
				field = value;
				if (Node != null)
				{
					OnTransformOrShapeChanged(null, null);
				}
			}
		}
	} = new RotRect(-1f, -1f, 2f, 2f, Direction.Zero);

	/// <summary>
	/// Gets or sets the collision layer that determines whether a collider can collide with this collidee.
	/// </summary>
	public int CollisionLayer
	{
		get;
		set
		{
			if (value < 0 || value > 31)
			{
				throw new ArgumentOutOfRangeException("value", "The specified collision layer must be between 0 and 31, inclusive.");
			}
			if (value != field)
			{
				field = value;
				SetNeedsReAddCollidable();
			}
		}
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
		RemoveFromCollidables();
	}

	/// <summary>
	/// Called when the transformation matrix or shape property has changed.
	/// </summary>
	private void OnTransformOrShapeChanged(object? sender, EventArgs? e)
	{
		RemoveFromCollidables();
		Node.TransformShapeToWorld(Shape);
		SetNeedsReAddCollidable();
	}

	/// <summary>
	/// Sets a flag that indicates that this component needs to be re-added to the scene root's list of collidable objects.
	/// </summary>
	protected void SetNeedsReAddCollidable()
	{
		if (RootNode != null && !_needsReAdd)
		{
			_needsReAdd = true;
			AddOneTimePreSceneUpdateCallback(ReAddCollidableCallback);
		}
	}

	/// <summary>
	/// Called by the SceneRoot when this component needs to be re-added to the root's list of collidable objects.
	/// </summary>
	private void ReAddCollidableCallback(SceneRoot root)
	{
		ReAddCollidable();
	}

	/// <summary>
	/// Re-adds this component to the scene root's list of collidable objects.
	/// </summary>
	private void ReAddCollidable()
	{
		if (_needsReAdd)
		{
			if (IsActive)
			{
				AddToCollidables();
			}
			_needsReAdd = false;
		}
	}

	/// <summary>
	/// Adds this collidee to the scene root's list of collidable objects.
	/// </summary>
	private void AddToCollidables()
	{
		if (_transformedShape != null)
		{
			RootNode.Collidables.Add(this, _transformedShape);
		}
	}

	/// <summary>
	/// Removes this collidee from the search container.
	/// </summary>
	private void RemoveFromCollidables()
	{
		if (_transformedShape != null)
		{
			RootNode.Collidables.Remove(this, _transformedShape);
		}
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		return new SceneCollidee
		{
			Shape = Shape,
			CollisionLayer = CollisionLayer
		};
	}
}
