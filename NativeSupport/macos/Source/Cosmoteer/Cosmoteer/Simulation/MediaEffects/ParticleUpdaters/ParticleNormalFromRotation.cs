using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Calculates a vector2 normal from an input rotation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ParticleNormalFromRotation")]
internal class ParticleNormalFromRotation : BaseParticleDataUpdater
{
	public override string TypeName => "Normal From Rotation";

	/// <summary>
	/// Gets or sets the data that stores the particle's rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (In, Angle)")]
	public ParticleDataID RotationIn { get; set; } = ParticleDataID.Allocate("rotation");

	/// <summary>
	/// Gets or sets the data that stores a normal representation of the input rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Normal (Out, Vector2)")]
	public ParticleDataID NormalOut { get; set; } = ParticleDataID.Allocate("normal");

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
		float* rotData = (float*)state.GetParticleData(RotationIn, ParticleDataType.Float) + startIndex;
		Vector2* nrmlData = (Vector2*)state.GetParticleData(NormalOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			Mathx.SinCos(rotData[i], out nrmlData[i].InternalVector.Y, out nrmlData[i].InternalVector.X);
		}
	}
}
