using System;
using Halfling.Geometry;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// Stores the state of a SceneNode's transform.
/// </summary>
public struct TransformState : IEquatable<TransformState>
{
	public Vector2 Location;

	public Angle Rotation;

	public Vector2 Scale;

	/// <summary>
	/// Initializes a new TransformState from the specified values.
	/// </summary>
	public TransformState(Vector2 location, Angle rotation, Vector2 scale)
	{
		Location = location;
		Rotation = rotation;
		Scale = scale;
	}

	/// <summary>
	/// Initializes a new TransformState from the specified SceneNode.
	/// </summary>
	public TransformState(SceneNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		Location = node.Location;
		Rotation = node.Rotation;
		Scale = node.Scale;
	}

	/// <summary>
	/// Returns whether this TransformState is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is TransformState ts)
		{
			return Equals(ts);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this TransformState is equal to the specified TransformState.
	/// </summary>
	public readonly bool Equals(TransformState ts)
	{
		if (Location.Equals(in ts.Location) && Rotation.Equals(ts.Rotation))
		{
			return Scale.Equals(in ts.Scale);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this TransformState.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Location.GetHashCode();
		hash = hash * 23 + Rotation.GetHashCode();
		return hash * 23 + Scale.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this TransformState.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Location={Location},Rotation={Rotation},Scale={Scale}}}";
	}

	/// <summary>
	/// Returns whether the specified TransformStates are equal.
	/// </summary>
	public static bool operator ==(TransformState ts1, TransformState ts2)
	{
		return ts1.Equals(ts2);
	}

	/// <summary>
	/// Returns whether the specified TransformStates are not equal.
	/// </summary>
	public static bool operator !=(TransformState ts1, TransformState ts2)
	{
		return !ts1.Equals(ts2);
	}
}
