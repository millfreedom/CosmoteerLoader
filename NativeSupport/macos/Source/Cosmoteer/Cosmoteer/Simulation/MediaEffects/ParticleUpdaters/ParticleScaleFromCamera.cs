using Halfling;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial scale based on the current camera zoom level.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ScaleFromCamera")]
internal class ParticleScaleFromCamera : BaseParticleDataUpdater
{
	public override string TypeName => "Scale From Camera Zoom";

	/// <summary>
	/// Gets or sets the data that stores the particle's scale.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale (Out, Float)")]
	public ParticleDataID ScaleOut { get; set; } = ParticleDataID.Allocate("scale");

	/// <summary>
	/// Gets or sets the factor by which the zoom will be scaled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale Factor")]
	public float ScaleFactor { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the exponent that will be applied to the zoom.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Zoom Exponent")]
	public float ZoomExponent { get; set; } = 1f;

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
		float zoom = Mathx.Pow(ep.HitShip?.Sim.Camera.WorldUniformScale ?? 1f, ZoomExponent);
		float s = zoom * ScaleFactor;
		float* scaleOutData = (float*)state.GetParticleData(ScaleOut, ParticleDataType.Float) + startIndex;
		for (int i = 0; i < count; i++)
		{
			scaleOutData[i] = s;
		}
	}
}
