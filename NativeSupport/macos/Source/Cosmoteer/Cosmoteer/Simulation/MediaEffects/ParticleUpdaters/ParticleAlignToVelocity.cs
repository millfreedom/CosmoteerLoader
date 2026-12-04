using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial rotation to point in the direction of its velocity.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "AlignToVelocity")]
internal class ParticleAlignToVelocity : BaseParticleDataUpdater
{
	public override string TypeName => "Align To Velocity";

	/// <summary>
	/// Gets or sets the data that stores the particle's velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (In, Vector2)")]
	public ParticleDataID VelocityIn { get; set; } = ParticleDataID.Allocate("velocity");

	/// <summary>
	/// Gets or sets the data that stores the particle's rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (In/Out, Angle)")]
	public ParticleDataID RotationInOut { get; set; } = ParticleDataID.Allocate("rot");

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
		Vector2* velData = (Vector2*)state.GetParticleData(VelocityIn, ParticleDataType.Vector2) + startIndex;
		float* rotData = (float*)state.GetParticleData(RotationInOut, ParticleDataType.Float) + startIndex;
		for (int i = 0; i < count; i++)
		{
			Vector2 normalizedVector = velData[i].Normalize();
			rotData[i] += Mathx.Atan2(normalizedVector.Y, normalizedVector.X);
		}
	}
}
