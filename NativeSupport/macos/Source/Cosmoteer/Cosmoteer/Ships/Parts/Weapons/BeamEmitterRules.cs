using Cosmoteer.Bullets.Hits;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// The rules for a weapon emitter that emits beams.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BeamEmitter")]
[ReflectivePortableHashing(Explicit = true)]
internal class BeamEmitterRules : EmitterRules
{
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[TrackMultipleReferences]
	public class BeamHitRules : HitRules
	{
		/// <summary>
		/// Hit effects performed only when the <see cref="F:Cosmoteer.Ships.Parts.Weapons.BeamEmitterRules.ConditionalEffectToggle" /> is true.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? ConditionalHitEffects;

		/// <summary>
		/// Media effects played only when the <see cref="F:Cosmoteer.Ships.Parts.Weapons.BeamEmitterRules.ConditionalEffectToggle" /> is true.
		/// </summary>
		[Serialize(Optional = true)]
		public MultiMediaEffectRules? ConditionalMediaEffects;
	}

	public static readonly ID<float> RampUpID = new ID<float>("RampUpT");

	public static readonly ID<float> RangeID = new ID<float>("RangeT");

	public static readonly ID<IComponentTriggerProvider> HitIntervalElapsedID = new ID<IComponentTriggerProvider>("HitIntervalElapsed");

	[Serialize]
	[PortableHash]
	public ModifiableFloat Range;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? StretchRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat>? IdealRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> IdealRadius = new Range<ModifiableFloat>(0f);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ClipRangeToTarget;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat>? RandomOffsetRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Width;

	/// <summary>
	/// The width of the beam's secondary collision check. The closer hit of the two checks is used for effects, allowing for 'proximity' hits with a more narrow criteria.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? SecondaryWidth;

	/// <summary>
	/// The filter used for the beam's secondary collision check, if <see cref="F:Cosmoteer.Ships.Parts.Weapons.BeamEmitterRules.SecondaryWidth" /> is greater than 0.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter SecondaryFilter = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		Crew = false,
		StructuralHealth = false,
		Self = false
	};

	/// <summary>
	/// The filter, if any, that the primary collision result is checked against in order to abort the secondary collision check.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? SecondaryOverrideFilter;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter ShieldCollisions = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		TargetedFriendlies = true,
		Self = false
	};

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter CrewCollisions = new EffectFilter(EffectFilter.Defaults.CollisionsOff);

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter AttenuatorCollisions = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true, AlternateAliases = new string[] { "SourceShipLowCollisions" })]
	[PortableHash]
	public bool FriendlyShipLowCollisions = true;

	[Serialize(Optional = true, AlternateAliases = new string[] { "SourceShipHighCollisions" })]
	[PortableHash]
	public bool FriendlyShipHighCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NonFriendlyShipLowCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NonFriendlyShipHighCollisions = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PenetratesStructure = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseHitNormalAsWorldDirection;

	/// <summary>
	/// The distance backwards that the beam raycast is extended to help detect fixtures overlapping the emitter.
	/// Collisions detected within this distance will register at the beam emission location.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float AntiPhasingRaycastDistance;

	/// <summary>
	/// Whether a separate test is performed to detect overlap with a collider at the emission point.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ColliderOverlapTest;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt? AttenuationLimit;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitAttenuator;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitOperational;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitShield;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitStructural;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitCrew;

	[Serialize(Optional = true)]
	[PortableHash]
	public BeamHitRules? HitNothing;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ConditionalEffectToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Duration = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime HitInterval = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool KeepLengthWhenHitNothing;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ResourceUsageScaleOverRange = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> HitEffectsScaleOverRange = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ValueOverRange = 1f;

	[Serialize(Optional = true)]
	public Range<float> MediaEffectsScaleOverRange = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ResourceUsageScaleOverRampUp = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> HitEffectsScaleOverRampUp = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ValueOverRampUp = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> MediaEffectsScaleOverRampUp = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertRangeScaling;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? EffectsScaleFactor;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ValueScaleFactor;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UpdateScaleFactorsPerEmit;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime RampUpTime = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequireHitForRampUp;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time InitHitLengthResetDelay;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? BeamMediaEffects;

	[Serialize(Optional = true)]
	public Vector2 BeamMediaEffectsOffset;

	[Serialize(Optional = true)]
	public ModifiableFloat BeamMediaEffectsIntensity = 1f;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? AttachBeamMediaEffectsTo;

	[Serialize(Optional = true)]
	public ModifiableFloat? ColorRed;

	[Serialize(Optional = true)]
	public ModifiableFloat? ColorGreen;

	[Serialize(Optional = true)]
	public ModifiableFloat? ColorBlue;

	[Serialize(Optional = true)]
	public ModifiableFloat? ColorAlpha;

	[Serialize(Optional = true)]
	public float BeamMediaEffectsLengthOffset;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableAngle> Spread = new Range<ModifiableAngle>(0f);

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableAngle>? PelletSpread;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool EvenPelletSpread;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? StartMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? EndMediaEffects;

	/// <summary>
	/// Reads a new BeamEmitterRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BeamEmitterRules(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new BeamEmitter(this);
	}

	/// <summary>
	/// Returns the maximum effective range of the emitted armament.
	/// </summary>
	public override float GetRange<TStatusValue>(in ValueModificationData<TStatusValue> data)
	{
		return Range.GetValue(in data);
	}

	/// <summary>
	/// Returns the ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public override float GetIdealRange<TStatusValue>(float targetRadius, in ValueModificationData<TStatusValue> data)
	{
		if (!IdealRange.HasValue)
		{
			return Range.GetValue(in data);
		}
		float t = Mathx.InverseLerp(IdealRadius.Min.GetValue(in data), IdealRadius.Max.GetValue(in data), targetRadius);
		return Mathx.Lerp(IdealRange.Value.Min.GetValue(in data), IdealRange.Value.Max.GetValue(in data), t);
	}

	/// <summary>
	/// Returns whether the rules specify any custom color channels.
	/// </summary>
	public bool HasCustomColorChannels()
	{
		if (ColorRed == null && ColorGreen == null && ColorBlue == null)
		{
			return ColorAlpha != null;
		}
		return true;
	}
}
