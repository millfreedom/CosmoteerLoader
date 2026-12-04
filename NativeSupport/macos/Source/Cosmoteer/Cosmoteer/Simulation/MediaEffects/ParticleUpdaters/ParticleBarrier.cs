using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Prevents particles from going past a barrier. The barrier is defined using with a ushort ID and can be changed after the particle spawns.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "Barrier")]
internal class ParticleBarrier : BaseParticleDataUpdater
{
	private static readonly (Vector2 Loc, Vector2 Nrml)[] s_barriers = new (Vector2, Vector2)[65536];

	private static ushort s_nextBarrierID;

	public override string TypeName => "Barrier";

	/// <summary>
	/// Gets or sets the index of the particle barrier.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Barrier ID (In, Int)")]
	public ParticleDataID BarrierIDIn { get; set; } = ParticleDataID.Allocate("barrier");

	/// <summary>
	/// Gets or sets the data that stores the location of the particle.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In, Vector2)")]
	public ParticleDataID LocationIn { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Allocates a new particle barrier and initializes it with the specified location and normal.
	/// </summary>
	/// <param name="loc">The location of the barrier in world space.</param>
	/// <param name="nrml">The direction normal past which particles will be stopped, or zero/zero to disable the barrier.</param>
	public static ushort AllocBarrier(Vector2 loc = default(Vector2), Vector2 nrml = default(Vector2))
	{
		ushort id = s_nextBarrierID++;
		s_barriers[id] = (Loc: loc, Nrml: nrml);
		return id;
	}

	/// <summary>
	/// Sets the location and normal of the specified particle barrier.
	/// </summary>
	/// <param name="loc">The location of the barrier in world space.</param>
	/// <param name="nrml">The direction normal past which particles will be stopped, or zero/zero to disable the barrier.</param>
	public static void SetBarrier(ushort id, Vector2 loc, Vector2 nrml)
	{
		s_barriers[id] = (Loc: loc, Nrml: nrml);
	}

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
		uint* idData = (uint*)state.GetParticleData(BarrierIDIn, ParticleDataType.Int) + startIndex;
		Vector2* locData = (Vector2*)state.GetParticleData(LocationIn, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			int particleIndex = startIndex + i;
			if (particleIndex >= state.ParticleCount)
			{
				break;
			}
			var (barrierLoc, barrierNrml) = s_barriers[idData[i]];
			if (barrierNrml != Vector2.Zero && (locData[i] - barrierLoc).Dot(in barrierNrml) > 0f)
			{
				state.DeleteParticles(particleIndex, 1);
				i--;
			}
		}
	}
}
