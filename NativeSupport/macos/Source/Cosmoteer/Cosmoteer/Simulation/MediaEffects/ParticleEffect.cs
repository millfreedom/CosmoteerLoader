using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Plays a particle effect at the location of the attached node.
/// </summary>
internal class ParticleEffect : MediaEffect, IDisposable
{
	private SimParticleSystem? _sps;

	private ParticleEmitter? _pe;

	/// <summary>
	/// Gets the ParticleEffectRules for this ParticleEffect.
	/// </summary>
	public ParticleEffectRules Rules { get; }

	/// <summary>
	/// Creates a new ParticleEffect component for the specified ParticleEffectRules.
	/// </summary>
	public ParticleEffect(ParticleEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		UpdateBucket = 16;
		UpdatingEnabled = false;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this ParticleEffect.
	/// </summary>
	public void Dispose()
	{
		if (_sps != null && Rules.Sharing == ParticleEffectSharing.None)
		{
			_sps.Dispose();
			_sps = null;
		}
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		float intensity = Parameters.Intensity;
		float roofOpacity = Parameters.RoofOpacity;
		if (intensity < Rules.MinIntensity || (Rules.ToggleWithRoofOpacity && roofOpacity == 0f) || (!Settings.FancyParticles && Rules.IsFancy) || (Settings.FancyParticles && Rules.IsSimple) || (!Settings.FancyLighting && Rules.IsFancyLight) || (Settings.FancyLighting && Rules.IsSimpleLight))
		{
			return false;
		}
		if (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters))
		{
			return false;
		}
		if (!IsOnScreenForEmission())
		{
			return false;
		}
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		float emissionScale = 1f;
		if (Rules.ScaleEmissionWithIntensity)
		{
			emissionScale *= intensity;
		}
		if (Rules.ScaleEmissionWithBeamLength)
		{
			emissionScale *= Parameters.BeamLength;
		}
		if (Rules.ScaleEmissionWithWorldVelocity)
		{
			emissionScale *= Parameters.WorldVelocity.Length;
		}
		if (Rules.ScaleEmissionWithPartSize)
		{
			Vector2 size = Parameters.HitPart?.WorldSize ?? Vector2.One;
			emissionScale *= size.X * size.Y;
		}
		if (Rules.ScaleEmissionWithPartPhysicalSize)
		{
			Vector2 size2 = Parameters.HitPart?.WorldPhysicalSize ?? Vector2.One;
			emissionScale *= size2.X * size2.Y;
		}
		if (Rules.MaxParticleCount < int.MaxValue && _sps != null)
		{
			emissionScale *= 1f - (float)_sps.ParticleCount / (float)Rules.MaxParticleCount;
		}
		using (DataStack.PushStackFrame())
		{
			DataStack.Set(Node);
			DataStack.Set(Parameters);
			switch (Rules.Sharing)
			{
			case ParticleEffectSharing.None:
				_sps = new SimParticleSystem(App.Graphics, Rules.Def, Rules.CaptureBackBuffer);
				_sps.DataStackParams = Parameters;
				_sps.EnableEmission = false;
				_sps.UpdateBucket = 15;
				_sps.RenderBucket = Rules.GetBucket(Parameters).ToRenderBucket();
				_sps.Node = Node;
				_sps.RenderInWorldSpace = Rules.UnsharedRenderInWorldSpace;
				_sps.UpdateInRealTime = Rules.UseRealTime;
				_sps.AfterUpdate += OnAfterUpdateParticles;
				Rules.EmitterDef.EmitOneShot(_sps, Rules.UseRealTime ? App.Clock.DeltaTime : RootNode.Clock.DeltaTime, emissionScale);
				return true;
			case ParticleEffectSharing.Global:
			{
				SimParticleSystem sps = Sim.SharedParticleSystems.Get(Rules.Def, Rules.GetBucket(Parameters), Rules.UseRealTime, Rules.CaptureBackBuffer);
				Rules.EmitterDef.EmitOneShot(sps, Rules.UseRealTime ? App.Clock.DeltaTime : RootNode.Clock.DeltaTime, emissionScale);
				return false;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public override void PlayContinuous(bool immediate)
	{
		switch (Rules.Sharing)
		{
		case ParticleEffectSharing.None:
			_sps = new SimParticleSystem(App.Graphics, Rules.Def, Rules.CaptureBackBuffer);
			_sps.DataStackParams = Parameters;
			_sps.EnableEmission = false;
			_sps.UpdateBucket = 15;
			_sps.RenderBucket = Rules.GetBucket(Parameters).ToRenderBucket();
			_sps.Node = Node;
			_sps.RenderInWorldSpace = Rules.UnsharedRenderInWorldSpace;
			_sps.UpdateInRealTime = Rules.UseRealTime;
			break;
		case ParticleEffectSharing.Global:
			_sps = Sim.SharedParticleSystems.Get(Rules.Def, Rules.GetBucket(Parameters), Rules.UseRealTime, Rules.CaptureBackBuffer);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		_pe = new ParticleEmitter(Rules.EmitterDef, _sps, Rules.EmitImmediately ? 1 : 0);
		UpdatingEnabled = true;
	}

	public override void PlayContinuous(Time playingSince)
	{
		PlayContinuous(immediate: false);
	}

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public override void EndContinuous(bool immediate)
	{
		_pe = null;
		if (Rules.Sharing == ParticleEffectSharing.None)
		{
			if (immediate || _sps.ParticleCount == 0)
			{
				_sps.Clear();
				_sps = null;
				OnFinished();
				UpdatingEnabled = false;
			}
			else
			{
				_sps.AfterUpdate += OnAfterUpdateParticles;
			}
		}
		else
		{
			_sps = null;
			OnFinished();
			UpdatingEnabled = false;
		}
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (_pe == null)
		{
			return;
		}
		float intensity = Parameters.Intensity;
		float roofOpacity = Parameters.RoofOpacity;
		if (intensity < Rules.MinIntensity || (Rules.ToggleWithRoofOpacity && roofOpacity == 0f) || (!Settings.FancyParticles && Rules.IsFancy) || (Settings.FancyParticles && Rules.IsSimple) || (!Settings.FancyLighting && Rules.IsFancyLight) || (Settings.FancyLighting && Rules.IsSimpleLight) || (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters)) || !IsOnScreenForEmission())
		{
			return;
		}
		float emissionScale = 1f;
		if (Rules.ScaleEmissionWithIntensity)
		{
			emissionScale *= intensity;
		}
		if (Rules.ScaleEmissionWithBeamLength)
		{
			emissionScale *= Parameters.BeamLength;
		}
		if (Rules.ScaleEmissionWithWorldVelocity)
		{
			emissionScale *= Parameters.WorldVelocity.Length;
		}
		if (Rules.ScaleEmissionWithPartSize)
		{
			Vector2 size = Parameters.HitPart?.WorldSize ?? Vector2.One;
			emissionScale *= size.X * size.Y;
		}
		if (Rules.ScaleEmissionWithPartPhysicalSize)
		{
			Vector2 size2 = Parameters.HitPart?.WorldPhysicalSize ?? Vector2.One;
			emissionScale *= size2.X * size2.Y;
		}
		if (Rules.MaxParticleCount < int.MaxValue)
		{
			emissionScale *= 1f - (float)_sps.ParticleCount / (float)Rules.MaxParticleCount;
		}
		_pe.EmissionScale = emissionScale;
		using (DataStack.PushStackFrame())
		{
			DataStack.Set(Node);
			DataStack.Set(Parameters);
			_pe.Update(Rules.UseRealTime ? App.Clock.DeltaTime : root.Clock.DeltaTime);
		}
	}

	/// <summary>
	/// Returns whether this particle effect is currently on-screen for the purposes of deciding whether to emit.
	/// </summary>
	private bool IsOnScreenForEmission()
	{
		if (_IsOnMainView() || _IsOnMiniview())
		{
			return _IsWithinSight();
		}
		return false;
		bool _IsOnMainView()
		{
			if (Rules.MaxEmissionZoom < float.MaxValue && Sim.Camera.UniformScale > Rules.MaxEmissionZoom)
			{
				return false;
			}
			if (Rules.DontEmitWhenOffScreen)
			{
				RotRect screenRect = Sim.WorldViewRect.Inflate(Rules.DontEmitWhenOffScreenSizeInflate, Rules.DontEmitWhenOffScreenSizeInflate);
				if (Rules.UseCustomShapeForOffScreenCheck)
				{
					ICustomEffectShape customShape = Parameters.CustomShape;
					return customShape.IntersectsWith(screenRect);
				}
				return screenRect.Contains(Node.WorldLocation);
			}
			return true;
		}
		bool _IsOnMiniview()
		{
			RotRect? worldMiniviewRect = Sim.WorldMiniviewRect;
			if (!worldMiniviewRect.HasValue)
			{
				return false;
			}
			RotRect miniviewRect = worldMiniviewRect.GetValueOrDefault();
			if (Rules.MaxEmissionZoom < float.MaxValue && Game.Gui.Miniview.CameraScale > Rules.MaxEmissionZoom)
			{
				return false;
			}
			if (Rules.DontEmitWhenOffScreen)
			{
				miniviewRect = miniviewRect.Inflate(Rules.DontEmitWhenOffScreenSizeInflate, Rules.DontEmitWhenOffScreenSizeInflate);
				if (Rules.UseCustomShapeForOffScreenCheck)
				{
					ICustomEffectShape customShape = Parameters.CustomShape;
					return customShape.IntersectsWith(miniviewRect);
				}
				return miniviewRect.IntersectsWith((IShape)Node.WorldLocation);
			}
			return true;
		}
		bool _IsWithinSight()
		{
			if (!Rules.DontEmitWhenOffScreen)
			{
				return true;
			}
			if (Rules.UseCustomShapeForOffScreenCheck)
			{
				ICustomEffectShape customShape = Parameters.CustomShape;
				if (!Sim.Ships.LocalPlayerSightCirclesIntersectWith(customShape, deterministic: false))
				{
					return false;
				}
			}
			else if (!Sim.Ships.LocalPlayerSightCirclesIntersectWith(new Circle(Node.WorldLocation, Rules.DontEmitWhenOffScreenSizeInflate), deterministic: false))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Called after particles have been updated.
	/// </summary>
	private void OnAfterUpdateParticles(object? sender, UpdateEventArgs e)
	{
		if (_pe == null && _sps.ParticleCount == 0)
		{
			_sps.AfterUpdate -= OnAfterUpdateParticles;
			_sps = null;
			Sim.EnqueueNonDeterministic(() =>
			{
				UpdatingEnabled = false;
			});
			OnFinished();
		}
	}
}
