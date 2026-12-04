using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// Stores parameters that provide additional customization to ship AIs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class AIParameters : ICloneable<AIParameters>, ICloneable
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float? PatrolRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? MinPatrolRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? PatrolOrigin;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? TargetAcquireRangeFromOrigin;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? TargetUnacquireRangeFromOrigin;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? StasisSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? ChanceToConsiderSurrenderingToPlayer;

	[Serialize(Optional = true)]
	[PortableHash]
	public ObjectID? FleetLeader;

	/// <summary>
	/// Creates a new empty AIParameters.
	/// </summary>
	public AIParameters()
	{
	}

	/// <summary>
	/// Reads an AIParameters from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected AIParameters(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.ReadOptionalFromPath("PatrolAroundWorldOrigin", defaultValue: false))
		{
			PatrolOrigin = Vector2.Zero;
		}
	}

	/// <summary>
	/// Generates the integrity hash for these parameters.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		(PatrolRadius ?? float.NaN).GetIntegrityHash(iHash);
		(MinPatrolRadius ?? float.NaN).GetIntegrityHash(iHash);
		(PatrolOrigin ?? Vector2.Zero).GetIntegrityHash(iHash);
		(TargetAcquireRangeFromOrigin ?? float.NaN).GetIntegrityHash(iHash);
		(TargetUnacquireRangeFromOrigin ?? float.NaN).GetIntegrityHash(iHash);
		(StasisSpeed ?? float.NaN).GetIntegrityHash(iHash);
		FleetLeader.GetValueOrDefault().GetIntegrityHash(iHash);
		(ChanceToConsiderSurrenderingToPlayer ?? float.NaN).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public AIParameters Clone()
	{
		return new AIParameters
		{
			PatrolRadius = PatrolRadius,
			MinPatrolRadius = MinPatrolRadius,
			PatrolOrigin = PatrolOrigin,
			TargetAcquireRangeFromOrigin = TargetAcquireRangeFromOrigin,
			TargetUnacquireRangeFromOrigin = TargetUnacquireRangeFromOrigin,
			StasisSpeed = StasisSpeed,
			FleetLeader = FleetLeader,
			ChanceToConsiderSurrenderingToPlayer = ChanceToConsiderSurrenderingToPlayer
		};
	}
}
