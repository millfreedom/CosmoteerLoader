using System;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial location to a random location on the effect's custom shape.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "LocationFromCustomShape")]
internal class ParticleLocationFromCustomShape : BaseParticleDataUpdater
{
	public override string TypeName => "Location From Custom Shape";

	/// <summary>
	/// Gets or sets the data that stores the particle's location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (Out, Vector2)")]
	public ParticleDataID LocationOut { get; set; } = ParticleDataID.Allocate("location");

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
		ICustomEffectShape customShape = ep.CustomShape ?? throw new Exception("Custom shape not available.");
		Vector2* locData = (Vector2*)state.GetParticleData(LocationOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			locData[i] = customShape.GetRandomPoint(rand);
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
