using Cosmoteer.Ships.Crew;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets the color of a particle to the current crew color.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "CrewColor")]
internal class ParticleCrewColor : BaseParticleDataUpdater
{
	public override string TypeName => "Crew Color";

	/// <summary>
	/// Gets or sets the data that stores the particle color.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color (Out, Color)")]
	public ParticleDataID ColorOut { get; set; } = ParticleDataID.Allocate("color");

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
		DataStack.TryGetValue<ShipCrew>(out var crew);
		Color c = crew?.Soul.Role?.Color.Displayed ?? Color.Red;
		Color* colorData = (Color*)state.GetParticleData(ColorOut, ParticleDataType.Color) + startIndex;
		for (int i = 0; i < count; i++)
		{
			colorData[i] = c;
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
