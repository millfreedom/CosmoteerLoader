using System;
using Cosmoteer.Game;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// The base class for in-simulation special effects played at a particular node location.
/// </summary>
internal abstract class MediaEffect : SceneComponent
{
	/// <summary>
	/// Gets the dynamic parameters used by this MediaEffect.
	/// </summary>
	public MediaEffectParams Parameters { get; }

	/// <summary>
	/// Gets the simulation in which this MediaEffect exists.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets the game in which this MediaEffect exists.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Invoked when the effect has finished playing.
	/// </summary>
	public event EventHandler<EventArgs>? Finished;

	/// <summary>
	/// Initializes this MediaEffect.
	/// </summary>
	protected MediaEffect(MediaEffectParams parameters)
	{
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		Parameters = parameters;
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public abstract bool PlayOneShot(bool suppressDelay = false);

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public abstract void PlayContinuous(bool immediate);

	/// <summary>
	/// <inheritdoc cref="M:Cosmoteer.Simulation.MediaEffects.MediaEffect.PlayContinuous(System.Boolean)" />
	/// </summary>
	/// <param name="playingSince">The time the effect should consider its start time (e.g. for fade-in).</param>
	public abstract void PlayContinuous(Time playingSince);

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public abstract void EndContinuous(bool immediate);

	/// <summary>
	/// Returns the debug text for this MediaEffect.
	/// </summary>
	public override string? ToString()
	{
		return GetType().Name;
	}

	/// <summary>
	/// Configures this game effect such that it will call its PlayOneShot() method (with suppressDelay=true) after the specified delay.
	/// </summary>
	/// <returns>Whether a delay was configured.</returns>
	protected bool ConfigureOneShotDelay(Time delay, bool suppressDelay)
	{
		if (!suppressDelay && delay > 0f)
		{
			DelayOneShot(delay);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Delays calling the PlayOneShot() method until the specified time has elapsed.
	/// </summary>
	private async void DelayOneShot(Time delay)
	{
		await RootNode.Clock.UntilElapsed(delay);
		if (!PlayOneShot(suppressDelay: true))
		{
			OnFinished();
		}
	}

	/// <summary>
	/// Should be called when this effect has finished playing.
	/// </summary>
	protected virtual void OnFinished()
	{
		Finished?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns the factor by which the effect should be multiplied based on the camera's distance to the attached node.
	/// </summary>
	protected float GetViewScaledDistanceFactor(FloatLookupTable? distToFactor, bool useCustomShape = false, bool checkInSight = false)
	{
		Vector2 listenerLoc = Sim.Camera.Location;
		Vector2 sourceLoc = (useCustomShape ? Parameters.CustomShape.FindClosestPoint(listenerLoc) : Node.WorldLocation);
		if (checkInSight && !Sim.Ships.LocalPlayerSightCirclesContains(sourceLoc, deterministic: false))
		{
			return 0f;
		}
		Vector2 viewSize = Sim.WorldViewRect.Size * 0.5f;
		if (viewSize.X.Equals(0f) || viewSize.Y.Equals(0f))
		{
			return 0f;
		}
		if (distToFactor == null)
		{
			return 1f;
		}
		Vector2 offset = (listenerLoc - sourceLoc).RotateAroundOrigin(Sim.WorldViewRectRotCos, 0f - Sim.WorldViewRectRotSin);
		Vector2 scaledOffset = new Vector2(offset.X / viewSize.X, offset.Y / viewSize.Y);
		float dist = Mathx.Max(Mathx.Abs(scaledOffset.X), Mathx.Abs(scaledOffset.Y));
		return distToFactor.Lookup(dist);
	}

	/// <summary>
	/// Returns the factor by which the effect should be multiplied based on the camera's zoom.
	/// </summary>
	protected float GetZoomFactor(FloatLookupTable? distToFactor)
	{
		if (distToFactor == null)
		{
			return 1f;
		}
		float zoom = Sim.Camera.UniformScale;
		return distToFactor.Lookup(zoom);
	}
}
