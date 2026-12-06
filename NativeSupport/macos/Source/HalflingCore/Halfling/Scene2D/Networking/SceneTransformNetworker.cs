using System.IO;
using Halfling.Geometry;
using Halfling.Network;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// A component that persists the state of a SceneNode's transform across the network.
/// </summary>
public class SceneTransformNetworker : SceneStateNetworker<TransformState>
{
	private readonly TransformPersistFlags _persistFlags;

	/// <summary>
	/// Gets or sets the ordered bucket in which network state is updated.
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
	/// Initializes a new SceneTransformNetworker.
	/// </summary>
	/// <param name="ownerID">The identifier of the Messenger that owns this networked component.</param>
	/// <param name="objectIndex">
	/// The object index of this networked component unique within its owner.
	/// A value of null will cause the index to be automatically generated.
	/// The actual automatically-generated index can be retrieved using the ObjectID property.
	/// </param>
	/// <param name="persistFlags">Which components of the NSceneNode's transform are persisted over the network.</param>
	public SceneTransformNetworker(MessengerID ownerID, int? objectIndex, TransformPersistFlags persistFlags = TransformPersistFlags.Default)
		: base(ownerID, objectIndex)
	{
		_persistFlags = persistFlags;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		UpdateState(root.Clock.DeltaTime);
	}

	/// <summary>
	/// Gets an object representing the current state.
	/// </summary>
	protected override TransformState GetCurrentState()
	{
		return new TransformState(Node);
	}

	/// <summary>
	/// Sets the current state to match the specified object.
	/// </summary>
	protected override void SetCurrentState(TransformState state)
	{
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			Node.Location = state.Location;
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			Node.Rotation = (Direction)state.Rotation;
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			Node.Scale = state.Scale;
		}
	}

	/// <summary>
	/// Writes the current state to the specified BinaryWriter.
	/// </summary>
	protected override void WriteStateTo(TransformState state, BinaryWriter writer)
	{
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			writer.Write(state.Location);
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			writer.Write(((Direction)state.Rotation).ToUInt16());
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			writer.Write(state.Scale);
		}
	}

	/// <summary>
	/// Reads a state object from the specified BinaryReader.
	/// </summary>
	protected override TransformState ReadStateFrom(BinaryReader reader)
	{
		TransformState ts = default;
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			ts.Location = reader.ReadVector2();
		}
		else
		{
			ts.Location = Vector2.Zero;
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			ts.Rotation = Direction.FromUInt16(reader.ReadUInt16());
		}
		else
		{
			ts.Rotation = Angle.Zero;
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			ts.Scale = reader.ReadVector2();
		}
		else
		{
			ts.Scale = Vector2.Zero;
		}
		return ts;
	}

	/// <summary>
	/// Returns a state linearly-interpolated between 'fromState' and 'toState' by 't'.
	/// </summary>
	protected override TransformState LerpStates(TransformState fromState, TransformState toState, float t)
	{
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			fromState.Location = Vector2.Lerp(in fromState.Location, in toState.Location, t);
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			fromState.Rotation = Direction.Lerp((Direction)fromState.Rotation, (Direction)toState.Rotation, t);
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			fromState.Scale = Vector2.Lerp(in fromState.Scale, in toState.Scale, t);
		}
		return fromState;
	}

	/// <summary>
	/// Returns the difference of 'leftState' minus 'rightState'.
	/// </summary>
	protected override TransformState DiffStates(TransformState leftState, TransformState rightState)
	{
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			leftState.Location -= rightState.Location;
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			leftState.Rotation = ((Direction)rightState.Rotation).AngleTo((Direction)leftState.Rotation);
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			leftState.Scale -= rightState.Scale;
		}
		return leftState;
	}

	/// <summary>
	/// Returns 'fromState' moved by 'delta', but not past 'toState' and not away from 'toState'.
	/// </summary>
	protected override TransformState ReconcileStateTowards(TransformState fromState, TransformState toState, TransformState delta)
	{
		if ((_persistFlags & TransformPersistFlags.Location) != 0)
		{
			fromState.Location.X = Mathx.ReconcileToward(fromState.Location.X, toState.Location.X, delta.Location.X);
			fromState.Location.Y = Mathx.ReconcileToward(fromState.Location.Y, toState.Location.Y, delta.Location.Y);
		}
		if ((_persistFlags & TransformPersistFlags.Rotation) != 0)
		{
			fromState.Rotation = ((Direction)fromState.Rotation).ReconcileToward((Direction)toState.Rotation, delta.Rotation);
		}
		if ((_persistFlags & TransformPersistFlags.Scale) != 0)
		{
			fromState.Scale.X = Mathx.ReconcileToward(fromState.Scale.X, toState.Scale.X, delta.Scale.X);
			fromState.Scale.Y = Mathx.ReconcileToward(fromState.Scale.Y, toState.Scale.Y, delta.Scale.Y);
		}
		return fromState;
	}
}
