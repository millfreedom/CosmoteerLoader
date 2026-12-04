using System;
using System.Collections.Generic;
using Halfling.Developer.Editing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Particles;

/// <summary>
/// Defines the behavior of a single particle emitter.
/// This object can be shared amongst multiple particle emitter instances.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectiveEditing(Explicit = true)]
public class ParticleEmitterDef
{
	/// <summary>
	/// Gets or sets the number of particles that are spawned every second.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float EmitPerSecond { get; set; }

	/// <summary>
	/// Gets or sets the number of particles that are spawned every time EmitOneShot() is called.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Range<int> EmitPerOneShot { get; set; }

	/// <summary>
	/// Gets a modifiable list containing the objects used to initialize particle data.
	/// These initializers will be run *before* the particle system's own initializers.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<IParticleDataUpdater> PreInitializers { get; } = new List<IParticleDataUpdater>();

	/// <summary>
	/// Gets a modifiable list containing the objects used to initialize particle data.
	/// These initializers will be run *after* the particle system's own initializers.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public List<IParticleDataUpdater> PostInitializers { get; } = new List<IParticleDataUpdater>();

	/// <summary>
	/// Immediately emits a number of particles into the specified IParticleEmitterTarget.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="emissionScale">The factor by which the number of emitted particles should be scaled.</param>
	public void EmitOneShot(IParticleEmitterTarget emitTo, Time dt, float emissionScale = 1f)
	{
		if (emitTo == null)
		{
			throw new ArgumentNullException("emitTo");
		}
		Rand r = emitTo.GetCurrentThreadRand();
		int count = r.Int32((int)Mathx.Ceiling((float)EmitPerOneShot.Min * emissionScale), (int)Mathx.Ceiling((float)EmitPerOneShot.Max * emissionScale));
		emitTo.EmitOneShot(count, dt, PreInitializers, PostInitializers, useEmissionScale: false);
	}

	/// <summary>
	/// Immediately emits the specified number of particles into the specified IParticleEmitterTarget.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="emissionScale">The factor by which the number of emitted particles should be scaled.</param>
	public void EmitOneShot(IParticleEmitterTarget emitTo, int count, Time dt, float emissionScale = 1f)
	{
		if (emitTo == null)
		{
			throw new ArgumentNullException("emitTo");
		}
		count = (int)Mathx.Ceiling((float)count * emissionScale);
		emitTo.EmitOneShot(count, dt, PreInitializers, PostInitializers, useEmissionScale: false);
	}
}
