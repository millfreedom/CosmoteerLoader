using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Timing;

namespace Halfling.Particles;

/// <summary>
/// Emits particles into an existing ParticleSystem.
/// </summary>
public class ParticleEmitter
{
	/// <summary>
	/// Stores information about particle emission rate that may be used by particle updaters and initializers.
	/// Available via the DataStack when emitting particles over time.
	/// </summary>
	public class EmissionRateInfo
	{
		public float EmitPerSecond;

		public float PartialAccumulatedParticle;
	}

	private float _accumulatedParticles;

	private EmissionRateInfo? _rateInfo;

	private ParticleEmitterDef p_def;

	/// <summary>
	/// Gets or sets the ParticleEmitterDef that defines the behavior of this particle emitter.
	/// </summary>
	public ParticleEmitterDef Def
	{
		get
		{
			return p_def;
		}
		[MemberNotNull("p_def")]
		set
		{
			p_def = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the IParticleEmitterTarget that this ParticleEmitter emits particles into.
	/// </summary>
	public IParticleEmitterTarget? EmitsTo { get; set; }

	/// <summary>
	/// Gets or sets the factor by which the number of emitted particles will be scaled.
	/// This effects both over-time emissions and (if the useEmissionScale parameter is true), one-shot emissions.
	/// </summary>
	public float EmissionScale { get; set; } = 1f;

	/// <summary>
	/// Creates a new ParticleEmitter.
	/// </summary>
	/// <param name="def">The ParticleEmitterDef that defines the behavior of this particle emitter.</param>
	/// <param name="emitsTo">The IParticleEmitterTarget that this ParticleEmitter will emit particles into.</param>
	public ParticleEmitter(ParticleEmitterDef def, IParticleEmitterTarget? emitsTo, float initialParticleEmissions)
	{
		if (def == null)
		{
			throw new ArgumentNullException("def");
		}
		Def = def;
		EmitsTo = emitsTo;
		_accumulatedParticles = initialParticleEmissions;
	}

	/// <summary>
	/// Emits some number of particles depending on the elapsed time.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	public void Update(Time dt)
	{
		if (EmitsTo == null)
		{
			return;
		}
		float emitPerSecond = Def.EmitPerSecond * EmissionScale;
		_accumulatedParticles += (float)dt * emitPerSecond;
		int countToEmit = (int)_accumulatedParticles;
		if (countToEmit <= 0)
		{
			return;
		}
		_accumulatedParticles -= countToEmit;
		if (_rateInfo == null)
		{
			_rateInfo = new EmissionRateInfo();
		}
		_rateInfo.EmitPerSecond = emitPerSecond;
		_rateInfo.PartialAccumulatedParticle = _accumulatedParticles;
		using (DataStack.PushStackFrame(_rateInfo))
		{
			EmitOneShot(countToEmit, dt, useEmissionScale: false);
		}
	}

	/// <summary>
	/// Immediately emits a number of particles according to the current ParticleEmitterDef.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(Time dt, bool useEmissionScale = true)
	{
		if (EmitsTo == null)
		{
			throw new InvalidOperationException("No EmitsTo particle system set.");
		}
		int count = EmitsTo.GetCurrentThreadRand().Int32(Def.EmitPerOneShot);
		EmitOneShot(count, dt, useEmissionScale);
	}

	/// <summary>
	/// Immediately emits the specified number of particles.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(int count, Time dt, bool useEmissionScale = true)
	{
		if (EmitsTo == null)
		{
			throw new InvalidOperationException("No EmitsTo particle system set.");
		}
		if (useEmissionScale)
		{
			count = (int)Mathx.Ceiling((float)count * EmissionScale);
		}
		EmitsTo.EmitOneShot(count, dt, Def.PreInitializers, Def.PostInitializers, useEmissionScale: false);
	}
}
