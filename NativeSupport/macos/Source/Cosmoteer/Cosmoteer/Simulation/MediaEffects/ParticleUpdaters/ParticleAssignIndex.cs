using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Writes a particle's index to a particle variable.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "AssignIndex")]
public class ParticleAssignIndex : BaseParticleDataUpdater
{
	public override string TypeName => "Assign Index";

	/// <summary>
	/// Gets or sets the data that will be set to the particle's index.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "DataOut" })]
	[Editable(Name = "Data (Out)")]
	public ParticleDataID IndexOut { get; set; } = ParticleDataID.Allocate("index");

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		int* indexData = (int*)state.GetParticleData(IndexOut, ParticleDataType.Int) + startIndex;
		for (int i = 0; i < count; i++)
		{
			indexData[i] = i + startIndex;
		}
	}
}
