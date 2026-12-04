using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial velocity based on the current effect intensity.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "VelocityFromIntensity")]
internal class ParticleVelocityFromIntensity : BaseParticleDataUpdater
{
	public override string TypeName => "Velocity From Intensity";

	/// <summary>
	/// Gets or sets the data that stores the particle's velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (Out, Vector2)")]
	public ParticleDataID VelocityOut { get; set; } = ParticleDataID.Allocate("velocity");

	/// <summary>
	/// Gets or sets the factor by which the intensity will be scaled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity Factor")]
	public Vector2 VelocityFactor { get; set; } = new Vector2(1f, 1f);

	/// <summary>
	/// Gets or sets the exponent that will be applied to the intensity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Intensity Exponent")]
	public float IntensityExponent { get; set; } = 1f;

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
		float intensity = Mathx.Pow(ep.Intensity, IntensityExponent);
		Vector2 v = intensity * VelocityFactor;
		Vector2* velData = (Vector2*)state.GetParticleData(VelocityOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			velData[i] = v;
		}
	}
}
