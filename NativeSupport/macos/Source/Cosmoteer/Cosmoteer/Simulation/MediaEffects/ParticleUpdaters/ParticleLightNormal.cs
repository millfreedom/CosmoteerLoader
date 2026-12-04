using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's light normal based on its current world position.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ParticleLightNormal")]
internal class ParticleLightNormal : BaseParticleDataUpdater
{
	public override string TypeName => "Set Light Normal";

	/// <summary>
	/// Gets or sets the data that stores the particle's location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In, Vector2)")]
	public ParticleDataID LocationIn { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the data that stores the particle's light normal.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Light Normal (Out, Vector3)")]
	public ParticleDataID LightNormalOut { get; set; } = ParticleDataID.Allocate("light_normal");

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
		Vector3* lightNormalData = (Vector3*)state.GetParticleData(LightNormalOut, ParticleDataType.Vector3) + startIndex;
		if (DataStack.TryGetValue<SimRoot>(out var sim))
		{
			SimRenderManager srm = sim.Rendering;
			for (int i = 0; i < count; i++)
			{
				lightNormalData[i] = srm.GetLightNormal(locData[i], useStandardLightHeight: true);
			}
		}
		else
		{
			Vector3 lightNormal = SimRoot.DefaultLightNormal;
			for (int j = 0; j < count; j++)
			{
				lightNormalData[j] = lightNormal;
			}
		}
	}
}
