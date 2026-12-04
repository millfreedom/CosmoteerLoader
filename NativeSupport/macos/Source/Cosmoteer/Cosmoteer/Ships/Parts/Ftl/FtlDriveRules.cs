using Cosmoteer.Data;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Ftl;

/// <summary>
/// Stores rules for an FTL drive component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlDrive")]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlDriveRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? PowerStorage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? FuelStorage;

	[Serialize]
	public float SpinDownDuration;

	[Serialize(Optional = true)]
	[PortableHash]
	public float JumpEfficiency = 1f;

	[Serialize]
	[PortableHash]
	public Range<float> JumpEfficiencyDistanceRange;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? JumpOutMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? JumpOutGateMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? JumpInMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? JumpInGateMediaEffects;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new FtlDrive(this);
	}

	/// <summary>
	/// Returns the jump efficiency provided by a drive of this type for a tile the specified distance from the drive.
	/// </summary>
	public float GetJumpEfficiency(float tileDist)
	{
		return (1f - Mathx.InverseLerp(JumpEfficiencyDistanceRange, tileDist)) * JumpEfficiency;
	}
}
