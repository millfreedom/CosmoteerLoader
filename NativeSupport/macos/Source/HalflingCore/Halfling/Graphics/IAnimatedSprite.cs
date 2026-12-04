using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Graphics;

/// <summary>
/// Exposes properties for retrieving sprite frames, interval, and wrap mode of an animated sprite.
/// </summary>
[DeserializeAs(typeof(AnimatedSprite))]
[ReflectiveSerialization(Explicit = true)]
public interface IAnimatedSprite
{
	/// <summary>
	/// Gets the Sprite frames that are animated in sequence.
	/// </summary>
	[Serialize]
	ISprite[] Frames { get; }

	/// <summary>
	/// Gets the time interval between each frame.
	/// </summary>
	[Serialize]
	Time Interval { get; }

	/// <summary>
	/// Gets the total time length of one loop of this AnimatedSprite.
	/// This property is equivalent to Frames.Length * Interval.
	/// </summary>
	Time Duration { get; }

	/// <summary>
	/// Gets or sets the number of frames that are displayed every second.
	/// This property is equivalent to 1 / Interval.
	/// </summary>
	float FramesPerSecond { get; }

	/// <summary>
	/// Gets how the animation should be wrapped upon reaching its end.
	/// </summary>
	[Serialize]
	AnimationWrapMode WrapMode { get; }

	/// <summary>
	/// Returns the index of the frame computed from the specified time.
	/// </summary>
	int GetFrame(Time time);

	/// <summary>
	/// Returns the Sprite of the frame computed from the specified time.
	/// </summary>
	ISprite GetSprite(Time time);
}
