using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Base class for single-quad <see cref="T:Cosmoteer.Simulation.MediaEffects.MediaEffect">MediaEffects</see>.
/// </summary>
/// <typeparam name="T">The primitive type containing vertex data</typeparam>
internal abstract class BaseQuadEffect<T> : MediaEffect where T : unmanaged
{
	/// <summary>
	/// Stores a batch of quads to be rendered.
	/// </summary>
	public class QuadBatch(BaseQuadEffectRules rules) : IQueuedRenderable
	{
		private readonly GraphicsList<T> _quads = new GraphicsList<T>(App.Graphics, PerformanceMode.DynamicStreaming);

		/// <summary>
		/// Allocates a new quad from the batch.
		/// </summary>
		/// <param name="first">True if the returned quad reference is the first to be allocated from the batch.</param>
		public ref T Alloc(out bool first)
		{
			first = _quads.Count == 0;
			return ref _quads.RefAdd();
		}

		/// <summary>
		/// Draws this batch of quads to the screen and resets the batch.
		/// </summary>
		public void Draw(SceneViewport viewport, SceneCamera camera, RotRect viewRect, int bucket)
		{
			if (rules.CaptureBackBuffer)
			{
				SimRoot sim = (SimRoot)camera.RootNode;
				App.Graphics.SetTexture(ShaderConstantIDs.CapturedBackBuffer, BackBuffer.Capture(bucket, sim.Rendering.IsRenderingMiniview));
			}
			if (rules.IsLight)
			{
				SimRoot sim2 = (SimRoot)camera.RootNode;
				using (App.Graphics.PushRenderTarget(sim2.Rendering.LightBuffer))
				{
					App.Graphics.SetToMaterial(rules.Sprite);
					_quads.Draw(App.Graphics);
				}
			}
			else
			{
				App.Graphics.SetToMaterial(rules.Sprite);
				_quads.Draw(App.Graphics);
			}
			_quads.Clear();
		}
	}

	protected static readonly Dictionary<BaseQuadEffectRules, QuadBatch> s_batchedQuads = new Dictionary<BaseQuadEffectRules, QuadBatch>();

	protected Time? _playingSince;

	protected Time? _fadingOutSince;

	protected float _smoothedIntensity;

	protected EventHandler<EventArgs>? _onIntensityChanged;

	public BaseQuadEffectRules Rules { get; }

	protected BaseQuadEffect(BaseQuadEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		RenderBucket = rules.Bucket.ToRenderBucket();
		RenderLayer = 8;
		UpdateBucket = 11;
		RenderingEnabled = false;
		UpdatingEnabled = false;
	}

	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (IsIncompatibleWithSettings())
		{
			return false;
		}
		EffectFilter? filter = Rules.Filter;
		if (filter != null && !filter.ValidateMediaEffect(Parameters))
		{
			return false;
		}
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		SetValuesOnOneShot();
		UpdatingEnabled = true;
		return true;
	}

	public override void PlayContinuous(bool immediate)
	{
		PlayContinuous(immediate ? Time.MinValue : RootNode.Clock.Time);
	}

	public override void PlayContinuous(Time playingSince)
	{
		SetValuesOnContinuous(playingSince);
		if (Parameters.Intensity > Rules.MinIntensity)
		{
			UpdatingEnabled = true;
			return;
		}
		if (_onIntensityChanged == null)
		{
			_onIntensityChanged = OnIntensityChanged;
		}
		Parameters.IntensityChanged += _onIntensityChanged;
	}

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public override void EndContinuous(bool immediate)
	{
		if (_smoothedIntensity > Rules.MinIntensity)
		{
			_fadingOutSince = (immediate ? Time.MinValue : RootNode.Clock.Time);
		}
		else
		{
			OnFinished();
		}
	}

	public override string? ToString()
	{
		return Rules.DebugName ?? base.ToString();
	}

	protected virtual void SetValuesOnOneShot()
	{
		_playingSince = RootNode.Clock.Time;
		_fadingOutSince = RootNode.Clock.Time + Rules.FadeInTime + Rules.HoldTime;
		_smoothedIntensity = 0f;
	}

	protected virtual void SetValuesOnContinuous(Time playingSince)
	{
		_playingSince = playingSince;
		_fadingOutSince = Time.MaxValue;
		_smoothedIntensity = 0f;
	}

	protected virtual bool IsIncompatibleWithSettings()
	{
		if ((Settings.FancyParticles || !Rules.IsFancy) && (!Settings.FancyParticles || !Rules.IsSimple) && (Settings.FancyLighting || !Rules.IsFancyLight) && (!Settings.FancyLighting || !Rules.IsSimpleLight) && (!Settings.FancyLighting || !Settings.FancyParticles || !Rules.IsSimpleOrSimpleLight))
		{
			if (Rules.IsLight)
			{
				return Sim.Rendering.LightBuffer == null;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when the effect intensity has been changed.
	/// </summary>
	private void OnIntensityChanged(object? sender, EventArgs e)
	{
		if (GetDesiredIntensity() > Rules.MinIntensity)
		{
			UpdatingEnabled = true;
			if (_onIntensityChanged == null)
			{
				_onIntensityChanged = OnIntensityChanged;
			}
			Parameters.IntensityChanged -= _onIntensityChanged;
		}
	}

	protected override void OnFinished()
	{
		_playingSince = null;
		_fadingOutSince = null;
		RenderingEnabled = false;
		UpdatingEnabled = false;
		if (Parameters.Intensity <= Rules.MinIntensity && _onIntensityChanged != null)
		{
			Parameters.IntensityChanged -= _onIntensityChanged;
		}
		base.OnFinished();
	}

	protected override void Update(SceneRoot root)
	{
		Time endTime = _fadingOutSince.Value + Rules.FadeOutTime;
		if (root.Clock.Time >= endTime)
		{
			OnFinished();
			return;
		}
		SetNeedsReBound();
		if (IsIncompatibleWithSettings())
		{
			RenderingEnabled = false;
			return;
		}
		EffectFilter? filter = Rules.Filter;
		if (filter != null && !filter.ValidateMediaEffect(Parameters))
		{
			RenderingEnabled = false;
			return;
		}
		Time deltaTime = root.Clock.DeltaTime;
		float desiredIntensity = GetDesiredIntensity();
		UpdateSmoothedIntensity(desiredIntensity, deltaTime);
		UpdateValues(deltaTime);
		if (_smoothedIntensity > Rules.MinIntensity)
		{
			RenderingEnabled = true;
			FinaliseValues(deltaTime);
			return;
		}
		RenderingEnabled = false;
		if (desiredIntensity <= Rules.MinIntensity)
		{
			UpdatingEnabled = false;
			if (_onIntensityChanged == null)
			{
				_onIntensityChanged = OnIntensityChanged;
			}
			Parameters.IntensityChanged += _onIntensityChanged;
		}
	}

	/// <summary>
	/// Update any relevant fields aside from <see cref="F:Cosmoteer.Simulation.MediaEffects.BaseQuadEffect`1._smoothedIntensity" />.
	/// </summary>
	protected virtual void UpdateValues(float deltaTime)
	{
	}

	/// <summary>
	/// Finalise any relevant fields. Runs when <see cref="P:Halfling.Scene2D.SceneComponent.RenderingEnabled" /> is true for this update.
	/// </summary>
	protected virtual void FinaliseValues(float deltaTime)
	{
	}

	/// <summary>
	/// Return the current desired intensity value.
	/// </summary>
	protected virtual float GetDesiredIntensity()
	{
		return Parameters.Intensity;
	}

	protected virtual void UpdateSmoothedIntensity(float desiredIntensity, float deltaTime)
	{
		float? intensitySmoothSpeed = Rules.IntensitySmoothSpeed;
		if (intensitySmoothSpeed.HasValue)
		{
			float intensitySmoothSpeed2 = intensitySmoothSpeed.GetValueOrDefault();
			float lastSmoothedIntensity = _smoothedIntensity;
			_smoothedIntensity = Mathx.Lerp(_smoothedIntensity, desiredIntensity, intensitySmoothSpeed2 * deltaTime);
			_smoothedIntensity = (lastSmoothedIntensity.Equals(_smoothedIntensity) ? desiredIntensity : _smoothedIntensity);
		}
		else
		{
			_smoothedIntensity = desiredIntensity;
		}
	}

	protected sealed override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (!IsIncompatibleWithSettings())
		{
			if (!s_batchedQuads.TryGetValue(Rules, out QuadBatch batch))
			{
				s_batchedQuads.Add(Rules, batch = new QuadBatch(Rules));
			}
			ref T quad = ref batch.Alloc(out var first);
			if (first)
			{
				Sim.EnqueueRenderable(batch);
			}
			GenerateQuadVertexData(ref quad, viewport, camera, root, viewRect);
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected abstract void GenerateQuadVertexData(ref T quad, SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect);
}
