using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Calculates a radian rotation from an input Vector2 normal.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ParticleRotationFromNormal")]
internal class ParticleRotationFromNormal : BaseParticleDataUpdater
{
	public override string TypeName => "Rotation From Normal";

	/// <summary>
	/// Gets or sets the data that stores a normal representation of the input rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Normal (In, Vector2)")]
	public ParticleDataID NormalIn { get; set; } = ParticleDataID.Allocate("normal");

	/// <summary>
	/// Gets or sets the data that stores the particle's rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (Out, Angle)")]
	public ParticleDataID RotationOut { get; set; } = ParticleDataID.Allocate("rotation");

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
		Vector2* nrmlData = (Vector2*)state.GetParticleData(NormalIn, ParticleDataType.Vector2) + startIndex;
		float* rotData = (float*)state.GetParticleData(RotationOut, ParticleDataType.Float) + startIndex;
		for (int i = 0; i < count; i++)
		{
			rotData[i] = Mathx.Atan2(nrmlData[i].Y, nrmlData[i].X);
		}
	}
}
