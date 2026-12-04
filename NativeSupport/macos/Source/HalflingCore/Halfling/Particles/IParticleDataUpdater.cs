using Halfling.Developer.Editing;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles;

/// <summary>
/// Must be implemented by objects that can update particle data.
/// </summary>
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
[EditorInstantiateSubclasses]
public interface IParticleDataUpdater
{
	/// <summary>
	/// Gets whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// </summary>
	bool AllowMultithreading { get; }

	/// <summary>
	/// Gets whether this IParticleDataUpdater should be executed immediately after a new particle is initialized.
	/// </summary>
	bool UpdateAfterInit { get; }

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand);
}
