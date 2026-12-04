using System;
using Halfling.Geometry;
using Halfling.Scene2D.Physics;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// Stores the state of a SceneNode's physics properties.
/// </summary>
public struct PhysicsState : IEquatable<PhysicsState>
{
	public Vector2 WorldCenter;

	public Vector2 LocalCenter;

	public Angle Rotation;

	public Vector2 LinearVelocity;

	public Angle AngularVelocity;

	/// <summary>
	/// Initializes a new PhysicsState from the specified values.
	/// </summary>
	public PhysicsState(Vector2 worldCenter, Vector2 localCenter, Angle rotation, Vector2 linearVelocity, Angle angularVelocity)
	{
		WorldCenter = worldCenter;
		LocalCenter = localCenter;
		Rotation = rotation;
		LinearVelocity = linearVelocity;
		AngularVelocity = angularVelocity;
	}

	/// <summary>
	/// Initializes a new PhysicsState from the specified ScenePhysicsWrapper.
	/// </summary>
	public PhysicsState(ScenePhysicsWrapper pw)
	{
		if (pw == null)
		{
			throw new ArgumentNullException("pw");
		}
		WorldCenter = pw.Body.WorldCenter;
		LocalCenter = pw.Body.LocalCenter;
		Rotation = pw.Rotation;
		LinearVelocity = pw.LinearVelocity;
		AngularVelocity = pw.AngularVelocity;
	}

	/// <summary>
	/// Returns whether this PhysicsState is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is PhysicsState ps)
		{
			return Equals(ps);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this PhysicsState is equal to the specified PhysicsState.
	/// </summary>
	public readonly bool Equals(PhysicsState ps)
	{
		if (WorldCenter.Equals(in ps.WorldCenter) && LocalCenter.Equals(in ps.LocalCenter) && Rotation.Equals(ps.Rotation) && LinearVelocity.Equals(in ps.LinearVelocity))
		{
			return AngularVelocity.Equals(ps.AngularVelocity);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this PhysicsState.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + WorldCenter.GetHashCode();
		hash = hash * 23 + LocalCenter.GetHashCode();
		hash = hash * 23 + Rotation.GetHashCode();
		hash = hash * 23 + LinearVelocity.GetHashCode();
		return hash * 23 + AngularVelocity.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this PhysicsState.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{WorldCenter={WorldCenter},LocalCenter={LocalCenter},Rotation={Rotation},LinearVelocity={LinearVelocity},AngularVelocity={AngularVelocity}}}";
	}

	/// <summary>
	/// Returns whether the specified PhysicsStates are equal.
	/// </summary>
	public static bool operator ==(PhysicsState ps1, PhysicsState ps2)
	{
		return ps1.Equals(ps2);
	}

	/// <summary>
	/// Returns whether the specified PhysicsStates are not equal.
	/// </summary>
	public static bool operator !=(PhysicsState ps1, PhysicsState ps2)
	{
		return !ps1.Equals(ps2);
	}
}
