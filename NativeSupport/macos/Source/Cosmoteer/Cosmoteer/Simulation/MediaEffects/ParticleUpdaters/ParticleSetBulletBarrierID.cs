using Halfling;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Retrieves the barrier ID from the bullet and sets it in the particle data.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetBulletBarrierID")]
internal class ParticleSetBulletBarrierID : BaseParticleDataUpdater
{
	public override string TypeName => "Set Bullet Barrier ID";

	/// <summary>
	/// Gets or sets the index of the particle barrier.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Barrier ID (Out, Int)")]
	public ParticleDataID BarrierIDOut { get; set; } = ParticleDataID.Allocate("barrier");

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
		uint* idData = (uint*)state.GetParticleData(BarrierIDOut, ParticleDataType.Int) + startIndex;
		MediaEffectParams effectParams = DataStack.Get<MediaEffectParams>();
		ushort barrierID = effectParams.SourceBullet?.ParticleBarrierID ?? 0;
		for (int i = 0; i < count; i++)
		{
			idData[i] = barrierID;
		}
	}
}
