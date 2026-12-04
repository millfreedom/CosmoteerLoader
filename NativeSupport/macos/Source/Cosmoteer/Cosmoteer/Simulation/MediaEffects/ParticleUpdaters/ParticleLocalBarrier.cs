using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Prevents particles from going past a barrier. The barrier is defined entirely within the particle system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "LocalBarrier")]
internal class ParticleLocalBarrier : BaseParticleDataUpdater
{
	public override string TypeName => "Local Barrier";

	/// <summary>
	/// Gets or sets the data that stores the location of the particle.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In, Vector2)")]
	public ParticleDataID LocationIn { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the location of the particle barrier.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Barrier Location (In, Vector2)")]
	public ParticleDataID BarrierLocationIn { get; set; } = ParticleDataID.Allocate("barrierLocation");

	/// <summary>
	/// Gets or sets the normal of the particle barrier.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Barrier Normal (In, Vector2)")]
	public ParticleDataID BarrierNormalIn { get; set; } = ParticleDataID.Allocate("barrierNormal");

	/// <summary>
	/// Gets or sets whether to invert the barrier normal.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Invert Normal")]
	public bool InvertNormal { get; set; }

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
		Vector2* locData = (Vector2*)state.GetParticleData(LocationIn, ParticleDataType.Vector2) + startIndex;
		Vector2* barrierLocData = (Vector2*)state.GetParticleData(BarrierLocationIn, ParticleDataType.Vector2) + startIndex;
		Vector2* nrmlData = (Vector2*)state.GetParticleData(BarrierNormalIn, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			Vector2 delta = locData[i] - barrierLocData[i];
			Vector2 nrml = nrmlData[i];
			if (InvertNormal)
			{
				nrml = -nrml;
			}
			if (delta.Dot(in nrml) > 0f)
			{
				state.DeleteParticles(i, 1);
				count--;
			}
		}
	}
}
