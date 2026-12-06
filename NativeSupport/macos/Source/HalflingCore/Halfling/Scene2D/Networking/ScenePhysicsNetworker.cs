using System;
using System.IO;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Scene2D.Physics;
using Halfling.Timing;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// Persists the state of an object's physical properties across the network.
/// </summary>
public class ScenePhysicsNetworker : SceneStateNetworker<PhysicsState>
{
	private readonly ScenePhysicsWrapper _pw;

	private readonly bool _trackLocalCenter;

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
	/// Creates a new ScenePhysicsNetworker.
	/// </summary>
	/// <param name="physicsWrapper">The ScenePhysicsWrapper whose state will be persisted.</param>
	/// <param name="ownerID">The identifier of the Messenger that owns this networked component.</param>
	/// <param name="objectIndex">
	/// The object index of this networked component unique within its owner.
	/// A value of null will cause the index to be automatically generated.
	/// The actual automatically-generated index can be retrieved using the ObjectID property.
	/// </param>
	/// <param name="trackLocalCenter">If true, the object's LocalCenter will be tracked to handle changes to the object's center of mass.</param>
	public ScenePhysicsNetworker(ScenePhysicsWrapper physicsWrapper, MessengerID ownerID, int? objectIndex, bool trackLocalCenter = false)
		: base(ownerID, objectIndex)
	{
		if (physicsWrapper == null)
		{
			throw new ArgumentNullException("physicsWrapper");
		}
		_pw = physicsWrapper;
		_trackLocalCenter = trackLocalCenter;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		UpdateState(fixedUpdater.Interval);
	}

	/// <summary>
	/// Gets an object representing the current state.
	/// </summary>
	protected override PhysicsState GetCurrentState()
	{
		return new PhysicsState(_pw);
	}

	/// <summary>
	/// Sets the current state to match the specified object.
	/// </summary>
	protected override void SetCurrentState(PhysicsState state)
	{
		Vector2 localCenter = (_trackLocalCenter ? state.LocalCenter : ((Vector2)_pw.Body.LocalCenter));
		Vector2 curWorldCenter = _pw.Body.GetWorldPoint(localCenter);
		_pw.LinearVelocity = state.LinearVelocity + (state.WorldCenter - curWorldCenter);
		_pw.AngularVelocity = (float)state.AngularVelocity + (float)_pw.Rotation.AngleTo((Direction)state.Rotation);
	}

	/// <summary>
	/// Writes the current state to the specified BinaryWriter.
	/// </summary>
	protected override void WriteStateTo(PhysicsState state, BinaryWriter writer)
	{
		writer.Write(state.WorldCenter);
		if (_trackLocalCenter)
		{
			writer.Write(state.LocalCenter);
		}
		writer.Write(((Direction)state.Rotation).ToUInt16());
		writer.Write(state.LinearVelocity);
		writer.Write(state.AngularVelocity);
	}

	/// <summary>
	/// Reads a state object from the specified BinaryReader.
	/// </summary>
	protected override PhysicsState ReadStateFrom(BinaryReader reader)
	{
		PhysicsState ps = default;
		ps.WorldCenter = reader.ReadVector2();
		if (_trackLocalCenter)
		{
			ps.LocalCenter = reader.ReadVector2();
		}
		else
		{
			ps.LocalCenter = Vector2.Zero;
		}
		ps.Rotation = Direction.FromUInt16(reader.ReadUInt16());
		ps.LinearVelocity = reader.ReadVector2();
		ps.AngularVelocity = reader.ReadAngle();
		return ps;
	}

	/// <summary>
	/// Returns a state linearly-interpolated between 'fromState' and 'toState' by 't'.
	/// </summary>
	protected override PhysicsState LerpStates(PhysicsState fromState, PhysicsState toState, float t)
	{
		fromState.WorldCenter = Vector2.Lerp(in fromState.WorldCenter, in toState.WorldCenter, t);
		if (_trackLocalCenter)
		{
			fromState.LocalCenter = Vector2.Lerp(in fromState.LocalCenter, in toState.LocalCenter, t);
		}
		fromState.Rotation = Direction.Lerp((Direction)fromState.Rotation, (Direction)toState.Rotation, t);
		fromState.LinearVelocity = Vector2.Lerp(in fromState.LinearVelocity, in toState.LinearVelocity, t);
		fromState.AngularVelocity = Angle.Lerp(fromState.AngularVelocity, toState.AngularVelocity, t);
		return fromState;
	}

	/// <summary>
	/// Returns the difference of 'leftState' minus 'rightState'.
	/// </summary>
	protected override PhysicsState DiffStates(PhysicsState leftState, PhysicsState rightState)
	{
		leftState.WorldCenter -= rightState.WorldCenter;
		if (_trackLocalCenter)
		{
			leftState.LocalCenter -= rightState.LocalCenter;
		}
		ref Angle rotation = ref leftState.Rotation;
		rotation = (float)rotation - (float)rightState.Rotation;
		leftState.LinearVelocity -= rightState.LinearVelocity;
		ref Angle angularVelocity = ref leftState.AngularVelocity;
		angularVelocity = (float)angularVelocity - (float)rightState.AngularVelocity;
		return leftState;
	}

	/// <summary>
	/// Returns 'fromState' moved by 'delta', but not past 'toState' and not away from 'toState'.
	/// </summary>
	protected override PhysicsState ReconcileStateTowards(PhysicsState fromState, PhysicsState toState, PhysicsState delta)
	{
		fromState.WorldCenter.X = Mathx.ReconcileToward(fromState.WorldCenter.X, toState.WorldCenter.X, delta.WorldCenter.X);
		fromState.WorldCenter.Y = Mathx.ReconcileToward(fromState.WorldCenter.Y, toState.WorldCenter.Y, delta.WorldCenter.Y);
		if (_trackLocalCenter)
		{
			fromState.LocalCenter.X = Mathx.ReconcileToward(fromState.LocalCenter.X, toState.LocalCenter.X, delta.LocalCenter.X);
			fromState.LocalCenter.Y = Mathx.ReconcileToward(fromState.LocalCenter.Y, toState.LocalCenter.Y, delta.LocalCenter.Y);
		}
		fromState.Rotation = ((Direction)fromState.Rotation).ReconcileToward((Direction)toState.Rotation, delta.Rotation);
		fromState.LinearVelocity.X = Mathx.ReconcileToward(fromState.LinearVelocity.X, toState.LinearVelocity.X, delta.LinearVelocity.X);
		fromState.LinearVelocity.Y = Mathx.ReconcileToward(fromState.LinearVelocity.Y, toState.LinearVelocity.Y, delta.LinearVelocity.Y);
		fromState.AngularVelocity = Mathx.ReconcileToward(fromState.AngularVelocity, toState.AngularVelocity, delta.AngularVelocity);
		return fromState;
	}

	/// <summary>
	/// Returns the specified latest state extrapolated by the specified time into the future.
	/// The default implementation performs no extrapolation and simply returns the passed latest state.
	/// </summary>
	protected override PhysicsState ExtrapolateState(PhysicsState latestState, PhysicsState prevState, Time extrapolationTime, Time stateTimeDifference)
	{
		latestState.WorldCenter += latestState.LinearVelocity * (float)extrapolationTime;
		ref Angle rotation = ref latestState.Rotation;
		rotation = (float)rotation + (float)latestState.AngularVelocity * (float)extrapolationTime;
		return latestState;
	}
}
