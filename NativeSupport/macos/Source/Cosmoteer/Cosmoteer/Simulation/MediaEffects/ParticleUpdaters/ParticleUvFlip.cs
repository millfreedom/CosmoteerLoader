using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Flips a UV rect based upon an input vector2.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "UvFlip")]
public class ParticleUvFlip : BaseParticleDataUpdater
{
	public override string TypeName => "UV Flip";

	/// <summary>
	/// Gets or sets the data that stores the particle's sprite index.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Flip XY (In, Vector2)")]
	public ParticleDataID FlipXYIn { get; set; } = ParticleDataID.Allocate("flip_xy");

	/// <summary>
	/// Gets or sets the data that stores the particle's UV rect coordinates.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "UV Rect (In/Out, Float)")]
	public ParticleDataID UvRectInOut { get; set; } = ParticleDataID.Allocate("uv_rect");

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
		Vector2* flipData = (Vector2*)state.GetParticleData(FlipXYIn, ParticleDataType.Vector2) + startIndex;
		Rect* uvRectData = (Rect*)state.GetParticleData(UvRectInOut, ParticleDataType.Vector4) + startIndex;
		for (int i = 0; i < count; i++)
		{
			ref Rect r = ref uvRectData[i];
			if (flipData[i].X > 0.5f)
			{
				r.X += r.Width;
				r.Width = 0f - r.Width;
			}
			if (flipData[i].Y > 0.5f)
			{
				r.Y += r.Height;
				r.Height = 0f - r.Height;
			}
		}
	}
}
