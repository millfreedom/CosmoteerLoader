using System;
using Halfling.Particles;
using Halfling.Timing;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Emits particles into an existing SceneParticleSystem.
/// </summary>
public class SceneParticleEmitter : SceneComponent
{
	private readonly ParticleEmitter _pe;

	/// <summary>
	/// Gets or sets the ParticleEmitterDef that defines the behavior of this particle emitter.
	/// </summary>
	public ParticleEmitterDef Def
	{
		get
		{
			return _pe.Def;
		}
		set
		{
			_pe.Def = value;
		}
	}

	/// <summary>
	/// Gets or sets the IParticleEmitterTarget that this SceneParticleEmitter emits particles into.
	/// </summary>
	public IParticleEmitterTarget? EmitsTo
	{
		get
		{
			return _pe.EmitsTo;
		}
		set
		{
			_pe.EmitsTo = value;
		}
	}

	/// <summary>
	/// Gets or sets the factor by which the number of emitted particles will be scaled.
	/// This effects both over-time emissions and (if the useEmissionScale parameter is true), one-shot emissions.
	/// </summary>
	public float EmissionScale
	{
		get
		{
			return _pe.EmissionScale;
		}
		set
		{
			_pe.EmissionScale = value;
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which the particles are updated.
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
	/// Gets or sets whether the particles should be emitted in real-time as opposed to game time.
	/// </summary>
	public bool EmitInRealTime { get; set; }

	/// <summary>
	/// Creates a new SceneParticleEmitter.
	/// </summary>
	/// <param name="def">The ParticleEmitterDef that defines the behavior of this particle emitter.</param>
	/// <param name="emitsTo">The IParticleEmitterTarget that this SceneParticleEmitter will emit particles into.</param>
	public SceneParticleEmitter(ParticleEmitterDef def, IParticleEmitterTarget emitsTo)
	{
		if (def == null)
		{
			throw new ArgumentNullException("def");
		}
		_pe = new ParticleEmitter(def, emitsTo, 0f);
	}

	/// <summary>
	/// Immediately emits a number of particles according to the current ParticleEmitterDef.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(Time dt, bool useEmissionScale = true)
	{
		using (DataStack.PushStackFrame(Node))
		{
			_pe.EmitOneShot(dt, useEmissionScale);
		}
	}

	/// <summary>
	/// Immediately emits the specified number of particles.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(int count, Time dt, bool useEmissionScale = true)
	{
		using (DataStack.PushStackFrame(Node))
		{
			_pe.EmitOneShot(count, dt, useEmissionScale);
		}
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		using (DataStack.PushStackFrame(Node))
		{
			_pe.Update(EmitInRealTime ? App.Clock.DeltaTime : root.Clock.DeltaTime);
		}
	}
}
