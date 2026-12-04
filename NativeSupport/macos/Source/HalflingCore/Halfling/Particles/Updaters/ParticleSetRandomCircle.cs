using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Initializes the location of a particle within a circle.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetRandomCircle")]
public class ParticleSetRandomCircle : BaseParticleDataUpdater
{
	public override string TypeName => "Random Circle";

	/// <summary>
	/// Gets or sets the data that stores the particle velocities.
	/// This data will be modified.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (Out, Vector2)")]
	public ParticleDataID LocationOut { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the circle in which particles locations will be randomly chosen.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Circle Circle { get; set; }

	/// <summary>
	/// Gets or sets whether locations will be chosen on the circle's perimeter instead of inside it.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Perimeter { get; set; }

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
		if (Perimeter)
		{
			for (int i = 0; i < count; i++)
			{
				Angle a = rand.Angle();
				Vector2* num = locData + i;
				Circle circle = Circle;
				*num = circle.Center + Vector2.FromAngle(a) * Circle.Radius;
			}
		}
		else
		{
			for (int j = 0; j < count; j++)
			{
				locData[j] = rand.PointInside(Circle);
			}
		}
	}
}
