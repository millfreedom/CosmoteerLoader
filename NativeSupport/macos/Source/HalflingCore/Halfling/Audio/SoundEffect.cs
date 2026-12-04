using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Stores the Sound, volume, and speed properties of a sound SoundEffect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SoundEffect : ISoundEffect, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// Gets a collection Sound objects from which a random Sound will be selected to play.
	/// </summary>
	[Serialize(Optional = true)]
	public List<Sound>? Sounds { get; set; }

	/// <summary>
	/// Gets a collection Sound objects from which a random Sound will be selected to play.
	/// </summary>
	IReadOnlyList<Sound>? ISoundEffect.Sounds => Sounds;

	/// <summary>
	/// Gets or sets the range of volumes in which the actual volume of the sound effect will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Volume" })]
	public Range<float> VolumeRange { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the range of speeds in which the actual speed of the sound effect will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Speed" })]
	public Range<float> SpeedRange { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the range of start times in which the actual start time of the sound effect will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Start" })]
	public Range<Time> StartRange { get; set; }

	/// <summary>
	/// Gets or sets the filter, if any, to apply to the sound.
	/// </summary>
	[Serialize(Optional = true)]
	public FilterParams? Filter { get; set; }

	/// <summary>
	/// Creates a new Effect initialized with the default values.
	/// </summary>
	public SoundEffect()
	{
	}

	/// <summary>
	/// Creates a new Effect initialized with the specified values.
	/// </summary>
	public SoundEffect(Sound sound, float volume = 1f, float speed = 1f, Time start = default(Time))
	{
		Sounds = new List<Sound> { sound };
		VolumeRange = volume;
		SpeedRange = speed;
		StartRange = start;
	}

	/// <summary>
	/// Creates a new Effect initialized with the specified values.
	/// </summary>
	public SoundEffect(Sound sound, Range<float> volumeRange, Range<float> speedRange, Range<Time> startRange)
	{
		Sounds = new List<Sound> { sound };
		VolumeRange = volumeRange;
		SpeedRange = speedRange;
		StartRange = startRange;
	}

	/// <summary>
	/// Creates a new Effect initialized with the specified values.
	/// </summary>
	public SoundEffect(IEnumerable<Sound> sounds, float volume = 1f, float speed = 1f, Time start = default(Time))
	{
		Sounds = new List<Sound>(sounds);
		VolumeRange = volume;
		SpeedRange = speed;
		StartRange = start;
	}

	/// <summary>
	/// Creates a new Effect initialized with the specified values.
	/// </summary>
	public SoundEffect(IEnumerable<Sound> sounds, Range<float> volumeRange, Range<float> speedRange, Range<Time> startRange)
	{
		Sounds = new List<Sound>(sounds);
		VolumeRange = volumeRange;
		SpeedRange = speedRange;
		StartRange = startRange;
	}

	/// <summary>
	/// Creates a new Effect initialized from the specified SoundEffect.
	/// </summary>
	public SoundEffect(ISoundEffect soundEffect)
	{
		if (soundEffect == null)
		{
			throw new ArgumentNullException("soundEffect");
		}
		Sounds = ((soundEffect.Sounds != null) ? new List<Sound>(soundEffect.Sounds) : null);
		VolumeRange = soundEffect.VolumeRange;
		SpeedRange = soundEffect.SpeedRange;
		StartRange = soundEffect.StartRange;
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(s, node, member);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ReadContentFrom(s, source, member, progressTracker);
	}

	/// <summary>
	/// Converts the specified decibel delta to a volume, where a decibel value of 0.0 is equal to a volume of 1.0.
	/// </summary>
	public static float DbToVolume(float db)
	{
		return Mathx.Pow(10f, db / 20f);
	}

	/// <summary>
	/// Writes this SoundEffect to the specified ObjectText node.
	/// </summary>
	protected virtual void WriteTo(ObjectTextSerializer s, IOTNode node, MemberInfo? member)
	{
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		List<Sound> sounds = Sounds;
		if (sounds != null && sounds.Count > 1)
		{
			s.WriteToPath(g, "RandomSounds", Sounds);
		}
		else
		{
			sounds = Sounds;
			if (sounds != null && sounds.Count == 1)
			{
				s.WriteToPath(g, "Sound", Sounds[0]);
			}
		}
		if (!VolumeRange.Min.Equals(1f) || !VolumeRange.Max.Equals(1f))
		{
			s.WriteToPath(g, "Volume", VolumeRange);
		}
		if (!SpeedRange.Min.Equals(1f) || !SpeedRange.Max.Equals(1f))
		{
			s.WriteToPath(g, "Speed", SpeedRange);
		}
		if (!StartRange.Min.Equals(Time.Zero) || !StartRange.Max.Equals(Time.Zero))
		{
			s.WriteToPath(g, "Start", StartRange);
		}
		if (Filter.HasValue)
		{
			s.WriteToPath(g, "Filter", Filter);
		}
	}

	/// <summary>
	/// Reads the content of this SoundEffect from the specified ObjectText node.
	/// </summary>
	protected virtual void ReadContentFrom(ObjectTextSerializer s, IOTNode source, MemberInfo? member, ProgressTracker? pt)
	{
		if (!(source is OTGroupNode g))
		{
			throw new DeserializeException("Unable to read Material from non-Group node at path " + source.PathAndPosWithFile + ".");
		}
		Sound sound;
		if (s.TryReadFromPath<List<Sound>>(g, "RandomSounds", out var randomSounds))
		{
			Sounds = randomSounds;
		}
		else if (s.TryReadFromPath<Sound>(g, "Sound", out sound))
		{
			int num = 1;
			List<Sound> list = new List<Sound>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = sound;
			Sounds = list;
		}
		if (s.TryReadFromPath<Range<float>>(g, "Volume", out var volume))
		{
			VolumeRange = volume;
		}
		if (s.TryReadFromPath<Range<float>>(g, "Db", out var db))
		{
			Range<float> vol = VolumeRange;
			vol.Min *= DbToVolume(db.Min);
			vol.Max *= DbToVolume(db.Max);
			VolumeRange = vol;
		}
		if (s.TryReadFromPath<Range<float>>(g, "Speed", out var speed))
		{
			SpeedRange = speed;
		}
		if (s.TryReadFromPath<Range<Time>>(g, "Start", out var start))
		{
			StartRange = start;
		}
		if (s.TryReadFromPath<FilterParams>(g, "Filter", out var filter))
		{
			Filter = filter;
		}
	}
}
