using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's rotation based on its index.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "RandomRotationByIndex")]
public class ParticleRandomRotationByIndex : BaseParticleDataUpdater
{
	public override string TypeName => "Random Rotation By Index";

	/// <summary>
	/// Gets or sets the particle rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (In/Out, Float)")]
	public ParticleDataID RotationInOut { get; set; } = ParticleDataID.Allocate("rot");

	/// <summary>
	/// Gets or sets the margin that is used to restrict the rotational slice to avoid similar end rotations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Angle SafetyMargin { get; set; } = 1f;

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
		float* rotData = (float*)state.GetParticleData(RotationInOut, ParticleDataType.Float) + startIndex;
		float baseRot = rand.Angle();
		float slice = (float)Angle.ThreeSixty / (float)count;
		if (count == 1)
		{
			*rotData = baseRot;
			return;
		}
		for (int i = 0; i < count; i++)
		{
			rotData[i] = (float)rand.Angle(0f + (float)SafetyMargin / (float)count, slice - (float)SafetyMargin / (float)count) + slice * (float)i + baseRot;
		}
	}
}
