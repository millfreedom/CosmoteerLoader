using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Timing;

namespace Halfling.Scene2D.Sprites;

/// <summary>
/// Hooks into a SceneSpriteRenderer component, causing it to animate through a series of sprite frames over time.
/// </summary>
public class SceneSpriteAnimator<T> : SceneComponent, IAnimatedSprite where T : unmanaged
{
	private static readonly SparseEventKey E_FINISHED = new SparseEventKey();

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
	/// Gets or sets the target sprite component whose rendering will be hooked and animated.
	/// </summary>
	public SceneSpriteRenderer<T>? Target
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null && IsActive)
				{
					field.BeforeDraw -= OnBeforeDraw;
				}
				field = value;
				if (field != null && IsActive)
				{
					field.BeforeDraw += OnBeforeDraw;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the time that is used to calculate the desired animation frame.
	/// If Running is true, this value will be automatically increased on each frame.
	/// </summary>
	public Time FrameTime { get; set; }

	/// <summary>
	/// Gets or sets whether the FrameTime property will be automatically increased each frame.
	/// </summary>
	public bool Running { get; set; }

	/// <summary>
	/// Gets whether FrameTime is greater than Duration. Will always return false when WrapMode is not Clamp.
	/// </summary>
	public bool IsFinished
	{
		get
		{
			if (WrapMode == AnimationWrapMode.Clamp)
			{
				return FrameTime > Duration;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether the Target's node will be removed from its parent when the animation has finished.
	/// Only has an effect when WrapMode is Clamp.
	/// </summary>
	public bool UnparentWhenFinished { get; set; }

	/// <summary>
	/// Gets or sets the ordered bucket in which the animated sprite is updated.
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
	/// Invoked when FrameTime first exceeds Duration. Will only be invoked when WrapMode is Clamp.
	/// </summary>
	public event EventHandler<EventArgs>? Finished
	{
		add
		{
			_events.Add(E_FINISHED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_FINISHED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Creates a new SceneSpriteAnimator created from the specified AnimatedSprite.
	/// </summary>
	/// <param name="target">The sprite component whose rendering will be hooked and animated.</param>
	public SceneSpriteAnimator(IAnimatedSprite animatedSprite, SceneSpriteRenderer<T>? target = null)
	{
		Target = target;
		Running = true;
		SetTo(animatedSprite);
	}

	/// <summary>
	/// Creates a new SceneSpriteAnimator.
	/// </summary>
	/// <param name="frames">The series of Sprites in the animation.</param>
	/// <param name="interval">Time interval between each frame.</param>
	/// <param name="target">The sprite component whose rendering will be hooked and animated.</param>
	/// <param name="wrapMode">How the animation should be wrapped upon reaching its end.</param>
	public SceneSpriteAnimator(ISprite[] frames, Time interval, AnimationWrapMode wrapMode = AnimationWrapMode.Loop, SceneSpriteRenderer<T>? target = null)
	{
		Target = target;
		Running = true;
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
			AnimationWrapMode.Loop => Mathx.Wrap((int)((float)time * FramesPerSecond), 0, Frames.Length - 1), 
			AnimationWrapMode.Clamp => Mathx.Clamp((int)((float)time * FramesPerSecond), 0, Frames.Length - 1), 
			AnimationWrapMode.PingPong => Mathx.PingPong((int)((float)time * FramesPerSecond), 0, Frames.Length - 1), 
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
	/// Sets the properties of this SceneSpriteAnimator to match those of the specified AnimatedSprite.
	/// </summary>
	[MemberNotNull("p_frames")]
	public void SetTo(IAnimatedSprite animatedSprite)
	{
		if (animatedSprite == null)
		{
			throw new ArgumentNullException("animatedSprite");
		}
		Frames = animatedSprite.Frames;
		Interval = animatedSprite.Interval;
		WrapMode = animatedSprite.WrapMode;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (!Running)
		{
			return;
		}
		Time prevFrameTime = FrameTime;
		FrameTime += root.Clock.DeltaTime;
		if (WrapMode == AnimationWrapMode.Clamp && prevFrameTime <= Duration && FrameTime > Duration)
		{
			if (UnparentWhenFinished && Target?.Node != null)
			{
				Target.Node.Parent = null;
			}
			_events.Get<EventHandler<EventArgs>>(E_FINISHED)?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (Target != null)
		{
			Target.BeforeDraw += OnBeforeDraw;
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (Target != null)
		{
			Target.BeforeDraw -= OnBeforeDraw;
		}
	}

	/// <summary>
	/// Called immediately before the target is drawn.
	/// </summary>
	private void OnBeforeDraw(object? sender, DrawEventArgs e)
	{
		ISprite sprite = GetSprite(FrameTime);
		Target.CopyFrom(sprite);
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		return new SceneSpriteAnimator<T>(this, (SceneSpriteRenderer<T>)(Target?.Clone(clones)))
		{
			FrameTime = FrameTime,
			Running = Running,
			UnparentWhenFinished = UnparentWhenFinished
		};
	}
}
/// <summary>
/// Hooks into a SceneSpriteRenderer component, causing it to animate through a series of sprite frames over time.
/// </summary>
public class SceneSpriteAnimator : SceneSpriteAnimator<Quad>
{
	/// <summary>
	/// Creates a new SceneSpriteAnimator created from the specified AnimatedSprite.
	/// </summary>
	/// <param name="target">The sprite component whose rendering will be hooked and animated.</param>
	public SceneSpriteAnimator(IAnimatedSprite animatedSprite, SceneSpriteRenderer<Quad>? target = null)
		: base(animatedSprite, target)
	{
	}

	/// <summary>
	/// Creates a new SceneSpriteAnimator.
	/// </summary>
	/// <param name="frames">The series of Sprites in the animation.</param>
	/// <param name="interval">Time interval between each frame.</param>
	/// <param name="target">The sprite component whose rendering will be hooked and animated.</param>
	/// <param name="wrapMode">How the animation should be wrapped upon reaching its end.</param>
	public SceneSpriteAnimator(ISprite[] frames, Time interval, AnimationWrapMode wrapMode = AnimationWrapMode.Loop, SceneSpriteRenderer<Quad>? target = null)
		: base(frames, interval, wrapMode, target)
	{
	}
}
