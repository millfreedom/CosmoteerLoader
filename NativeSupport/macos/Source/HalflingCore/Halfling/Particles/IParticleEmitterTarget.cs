using System.Collections.Generic;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Particles;

/// <summary>
/// An object into which particles can be emitted.
/// </summary>
public interface IParticleEmitterTarget
{
	/// <summary>
	/// Adds and initializes the specified number of particles into this particle system.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="preInitializers">If not null, any additional initialization that should be run on the added particles *before* this system's own initializers.</param>
	/// <param name="postInitializers">If not null, any additional initialization that should be run on the added particles *after* this system's own initializers.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	void EmitOneShot(int count, Time dt, List<IParticleDataUpdater>? preInitializers = null, List<IParticleDataUpdater>? postInitializers = null, bool useEmissionScale = true);

	/// <summary>
	/// Returns a random number generator that is safe to be used by the calling thread.
	/// </summary>
	Rand GetCurrentThreadRand();
}
