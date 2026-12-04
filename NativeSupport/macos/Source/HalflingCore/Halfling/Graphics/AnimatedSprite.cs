using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Halfling.Graphics;

/// <summary>
/// Stores a series of Sprite frames to be animated in sequence.
/// </summary>
[TrackMultipleReferences]
public class AnimatedSprite : IAnimatedSprite, IGenericContentDeserializable, IGenericSerializable
{
	private ISprite[] p_frames;

	/// <summary>
	/// Gets or sets the Sprite frames that are animated in sequence.
	/// </summary>
	public ISprite[] Frames
	{
		get
		{
			return p_frames;
		}
		[MemberNotNull("p_frames")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value.Length == 0)
			{
				throw new ArgumentException("There must be at least one sprite frame.", "value");
			}
			p_frames = value;
		}
	}

	/// <summary>
	/// Gets or sets the time interval between each frame.
	/// </summary>
	public Time Interval { get; set; }

	/// <summary>
	/// Gets or sets the total time length of one loop of this AnimatedSprite.
	/// This property is equivalent to Frames.Length * Interval.
	/// Setting this property will adjust Interval such that Interval = Duration / Frames.Length.
	/// </summary>
	public Time Duration
	{
		get
		{
			return (float)Frames.Length * (float)Interval;
		}
		set
		{
			Interval = value / Frames.Length;
		}
	}

	/// <summary>
	/// Gets or sets the number of frames that are displayed every second.
	/// This property is equivalent to 1 / Interval.
	/// Setting this property will adjust Interval such that Interval = 1 / FramesPerSecond.
	/// </summary>
	public float FramesPerSecond
	{
		get
		{
			return 1f / Interval;
		}
		set
		{
			Interval = 1f / value;
		}
	}

	/// <summary>
	/// Gets or sets how the animation should be wrapped upon reaching its end.
	/// </summary>
	public AnimationWrapMode WrapMode { get; set; }

	/// <summary>
	/// Creates a new AnimatedSprite.
	/// </summary>
	/// <param name="frames">The series of Sprites in the animation.</param>
	/// <param name="interval">Time interval between each frame.</param>
	/// <param name="wrapMode">How the animation should be wrapped upon reaching its end.</param>
	public AnimatedSprite(ISprite[] frames, Time interval, AnimationWrapMode wrapMode = AnimationWrapMode.Loop)
	{
		if (frames == null)
		{
			throw new ArgumentNullException("frames");
		}
		if (frames.Length == 0)
		{
			throw new ArgumentException("There must be at least one sprite frame.", "frames");
		}
		Frames = frames;
		Interval = interval;
		WrapMode = wrapMode;
	}

	/// <summary>
	/// Returns the index of the frame computed from the specified time.
	/// </summary>
	public int GetFrame(Time time)
	{
		if (Interval == Time.Zero)
		{
			return 0;
		}
		return Mathx.Min(WrapMode switch
		{
			AnimationWrapMode.Loop => (int)(Mathx.Wrap(time, 0f, Duration) / Interval), 
			AnimationWrapMode.Clamp => (int)(Mathx.Clamp(time, 0f, Duration) / Interval), 
			AnimationWrapMode.PingPong => (int)(Mathx.PingPong(time, 0f, Duration) / Interval), 
			_ => throw new NotSupportedException($"AnimationWrapMode '{WrapMode}' is not supported."), 
		}, Frames.Length - 1);
	}

	/// <summary>
	/// Returns the Sprite of the frame computed from the specified time.
	/// </summary>
	public ISprite GetSprite(Time time)
	{
		return Frames[GetFrame(time)];
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Frames", Frames);
		writer.WriteToPath("Interval", Interval);
		writer.WriteToPath("WrapMode", WrapMode);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (reader.TryReadFromPath<Sprite>("AtlasSprite", out var atlasSprite))
		{
			int frameCount = reader.ReadFromPath<int>("FrameCount");
			IntVector2 frameSize = reader.ReadFromPath<IntVector2>("FrameSize");
			IntVector2 framePadding = reader.ReadOptionalFromPath("FramePadding", IntVector2.Zero);
			IntVector2 framesOffset = reader.ReadOptionalFromPath("FramesOffset", IntVector2.Zero);
			int framesPerRow = reader.ReadOptionalFromPath("FramesPerRow", int.MaxValue);
			Frames = new ISprite[frameCount];
			for (int i = 0; i < frameCount; i++)
			{
				int row = i / framesPerRow;
				int col = i % framesPerRow;
				int x = framesOffset.X + (frameSize.X + framePadding.X) * col;
				int y = framesOffset.Y + (frameSize.Y + framePadding.Y) * row;
				Sprite s = new Sprite(atlasSprite);
				s.UVRect = atlasSprite.Texture?.GetUVRect(new IntRect(x, y, frameSize.X, frameSize.Y)) ?? Rect.Zero;
				Frames[i] = s;
			}
		}
		else
		{
			Frames = reader.ReadFromPath<ISprite[]>("Frames");
		}
		float fps;
		if (reader.TryReadFromPath<Time>("Duration", out var duration))
		{
			Duration = duration;
		}
		else if (reader.TryReadFromPath<float>("FramesPerSecond", out fps))
		{
			FramesPerSecond = fps;
		}
		else
		{
			Interval = reader.ReadFromPath<Time>("Interval");
		}
		if (reader.TryReadFromPath<AnimationWrapMode>("WrapMode", out var mode))
		{
			WrapMode = mode;
		}
		else
		{
			WrapMode = AnimationWrapMode.Loop;
		}
	}
}
