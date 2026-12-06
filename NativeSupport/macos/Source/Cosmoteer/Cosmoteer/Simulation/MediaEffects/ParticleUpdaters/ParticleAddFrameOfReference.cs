using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Adds the frame of reference to the particle's velocity.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "AddFrameOfReference")]
internal class ParticleAddFrameOfReference : BaseParticleDataUpdater
{
	public override string TypeName => "Add Frame of Reference";

	/// <summary>
	/// Gets or sets the data that stores the converted location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (In/Out, Vector2)")]
	public ParticleDataID VelocityInOut { get; set; } = ParticleDataID.Allocate("velocity");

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
		MediaEffectParams ep = DataStack.Get<MediaEffectParams>();
		Vector2 vel = ep.FrameOfReference;
		Vector2* velData = (Vector2*)state.GetParticleData(VelocityInOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			velData[i] += vel;
		}
	}

	/// <summary>
	/// Returns whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// The default is true.
	/// </summary>
	protected override bool AllowMultithreading()
	{
		return false;
	}
}
