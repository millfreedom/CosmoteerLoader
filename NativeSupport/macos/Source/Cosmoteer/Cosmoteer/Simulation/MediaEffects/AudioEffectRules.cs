using Cosmoteer.Ships;
using Halfling;
using Halfling.Audio;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an in-game audio effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Audio")]
internal class AudioEffectRules : MediaEffectRules
{
	public Sound[] Sounds;

	[Serialize(Optional = true)]
	public ModifiableFloat Volume = 1f;

	[Serialize(Optional = true)]
	public float Speed = 1f;

	[Serialize(Optional = true)]
	public float SpeedVariation;

	[Serialize(Optional = true)]
	public Range<float> VolumeOverIntensity = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> SpeedOverIntensity = 1f;

	[Serialize(Optional = true)]
	public Range<float> IntensityBounds = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<Time> Start;

	[Serialize(Optional = true)]
	public Time RampUpTime;

	[Serialize(Optional = true)]
	public Time RampDownTime;

	[Serialize(Optional = true)]
	public bool RampAffectsSpeedIntensity;

	[Serialize(Optional = true)]
	public readonly DynamicVolumeRules? DynamicVolume;

	[Serialize(Optional = true)]
	public readonly DynamicFilterRules? DynamicFilter;

	[Serialize(Optional = true)]
	public bool StopFinishesLoop;

	[Serialize(Optional = true)]
	public int MaxConcurrent;

	[Serialize(Optional = true)]
	public ConcurrencyMode ConcurrencyMode;

	[Serialize(Optional = true)]
	public float MaxConcurrentVolume = 1f;

	[Serialize(Optional = true)]
	public Time? ConcurrencyDuration;

	[Serialize(Optional = true)]
	public bool AllowStacking = true;

	[Serialize(Optional = true)]
	public bool OnlyWhenInSight = true;

	[Serialize(Optional = true)]
	public readonly EffectFilter? Filter;

	/// <summary>
	/// Reads a new AudioEffectRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected AudioEffectRules(GenericSerialReader reader)
	{
		if (reader.TryReadFromPath<Sound[]>("RandomSounds", out var randomSounds))
		{
			Sounds = randomSounds;
		}
		else
		{
			Sounds = new Sound[1] { reader.ReadFromPath<Sound>("Sound") };
		}
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<float>("Db", out var db))
		{
			Volume.BaseValue *= SoundEffect.DbToVolume(db);
		}
		if (!reader.HasPath("MaxConcurrentVolume"))
		{
			MaxConcurrentVolume = Volume.BaseValue;
		}
	}

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		AudioEffect effect = new AudioEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
