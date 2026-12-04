using System;

namespace Halfling.Scene2D.Collision;

/// <summary>
/// Stores data for an event about a collision between nodes.
/// </summary>
public class CollisionEventArgs : EventArgs
{
	/// <summary>
	/// Gets the collider component that searched for the collision.
	/// </summary>
	public SceneCollider Collider { get; }

	/// <summary>
	/// Gets the collidee component that was found by the collider.
	/// </summary>
	public SceneCollidee Collidee { get; }

	/// <summary>
	/// Creates a new CollisionEventArgs.
	/// </summary>
	public CollisionEventArgs(SceneCollider collider, SceneCollidee collidee)
	{
		Collider = collider;
		Collidee = collidee;
	}
}
