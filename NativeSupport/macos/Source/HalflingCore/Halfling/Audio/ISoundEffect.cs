using System.Collections.Generic;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Exposes methods for retrieving the Sound, volume, and speed properties of a sound effect.
/// </summary>
[DeserializeAs(typeof(SoundEffect))]
[ReflectiveSerialization(Explicit = true)]
public interface ISoundEffect
{
	/// <summary>
	/// Gets a collection Sound objects from which a random Sound will be selected to play.
	/// </summary>
	[Serialize(Optional = true)]
	IReadOnlyList<Sound>? Sounds { get; }

	/// <summary>
	/// Gets the range of volumes in which the actual volume of the sound effect will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Volume" })]
	Range<float> VolumeRange { get; }

	/// <summary>
	/// Gets the range of speeds in which the actual speed of the sound effect will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Speed" })]
	Range<float> SpeedRange { get; }

	/// <summary>
	/// Gets the range of possible start times in which the actual start time will be chosen at random.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Start" })]
	Range<Time> StartRange { get; }

	/// <summary>
	/// Gets the filter, if any, to apply to the sound.
	/// </summary>
	[Serialize(Optional = true)]
	FilterParams? Filter { get; }
}
