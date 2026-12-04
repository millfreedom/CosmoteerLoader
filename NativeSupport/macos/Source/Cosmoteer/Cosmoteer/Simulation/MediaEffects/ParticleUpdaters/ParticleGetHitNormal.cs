using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Writes a hit normal to a particle variable.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "GetHitNormal")]
public class ParticleGetHitNormal : BaseParticleDataUpdater
{
	public override string TypeName => "Get Hit Normal";

	/// <summary>
	/// Gets or sets the data that will be set to the hit normal.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Hit Normal (Out)")]
	public ParticleDataID HitNormalOut { get; set; } = ParticleDataID.Allocate("hit_normal");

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
		Vector2* normalData = (Vector2*)state.GetParticleData(HitNormalOut, ParticleDataType.Vector2) + startIndex;
		MediaEffectParams effectParams = DataStack.Get<MediaEffectParams>();
		if (effectParams.HitNormal.HasValue)
		{
			for (int i = 0; i < count; i++)
			{
				normalData[i] = effectParams.HitNormal.Value;
			}
		}
	}
}
