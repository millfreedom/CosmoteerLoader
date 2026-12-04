using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for command rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BaseCommandRules
{
	[Serialize(Optional = true)]
	public ISoundEffect? IssueSound;

	[Serialize(Optional = true)]
	public ISoundEffect? ReplaceSound;

	[Serialize]
	[PortableHash]
	public Vector3 ThrusterSRFFactors;

	[Serialize]
	[PortableHash]
	public Vector3 ThrusterSRFStrafeFactors;

	[Serialize]
	[PortableHash]
	public float AvoidRadiusBuffer;

	[Serialize]
	[PortableHash]
	public float AvoidSlowdownAroundRadiusFactor;

	[Serialize]
	[PortableHash]
	public Range<Angle> AvoidSlowdownAroundRadiusAngleRange;

	[Serialize]
	[PortableHash]
	public float AvoidModeVelocityFactorThreshold;

	[Serialize]
	[PortableHash]
	public float AvoidanceMergeSpeedThreshold;

	[Serialize]
	[PortableHash]
	public float RepulseRadiusBufferMult;

	[Serialize]
	[PortableHash]
	public float AvoidInsignificantMassFactor;

	[Serialize]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>> AvoidableDoodadTags;

	[Serialize]
	[PortableHash]
	public float IgnoreCollisionTimeThreshold;

	[Serialize]
	public Color WeaponOutOfCoverageColorFactor;

	[Serialize]
	public Time WeaponCoverageFadeInDuration;
}
