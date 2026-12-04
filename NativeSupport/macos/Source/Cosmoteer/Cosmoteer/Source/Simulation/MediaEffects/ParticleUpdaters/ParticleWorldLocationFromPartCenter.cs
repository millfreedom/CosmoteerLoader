using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Source.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Sets a particle's initial location to the center of a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "WorldLocationFromPartCenter")]
internal class ParticleWorldLocationFromPartCenter : BaseParticleDataUpdater
{
	public override string TypeName => "World Location From Part Center";

	/// <summary>
	/// Gets or sets the data that stores the particle's location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (Out, Vector2)")]
	public ParticleDataID LocationOut { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets which type of part rect's center to use.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Center Type")]
	public PartRectType CenterType { get; set; }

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
		Vector2* locData = (Vector2*)state.GetParticleData(LocationOut, ParticleDataType.Vector2) + startIndex;
		MediaEffectParams effectParams = DataStack.Get<MediaEffectParams>();
		Part part = effectParams.HitPart;
		if (part != null)
		{
			Ship ship = part.Ship ?? effectParams.HitShip ?? throw new Exception("Ship not available.");
			Vector2 center = ((Rect)part.GetRect(CenterType)).Center;
			center = ship.TransformPointToWorld(center);
			for (int i = 0; i < count; i++)
			{
				locData[i] = center;
			}
		}
		else
		{
			for (int j = 0; j < count; j++)
			{
				locData[j] = Vector2.Zero;
			}
		}
	}
}
