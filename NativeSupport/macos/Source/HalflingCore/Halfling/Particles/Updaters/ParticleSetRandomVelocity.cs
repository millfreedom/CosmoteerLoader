using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Initializes the velocities of particles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetRandomVelocity")]
public class ParticleSetRandomVelocity : BaseParticleDataUpdater
{
	public override string TypeName => "Random Velocity";

	/// <summary>
	/// Gets or sets the data that stores the particle velocities.
	/// This data will be modified.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (Out, Vector2)")]
	public ParticleDataID VelocityOut { get; set; } = ParticleDataID.Allocate("velocity");

	/// <summary>
	/// Gets or sets the initial speed of particles as a random range.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Speed { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the initial direction of the particles as a random arc.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Range<Angle> Direction { get; set; } = new Range<Angle>(Angle.Zero, Angle.ThreeSixty);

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
		Vector2* velData = (Vector2*)state.GetParticleData(VelocityOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			float speed = rand.Single(Speed);
			Angle angle = rand.Angle(Direction);
			velData[i] = Vector2.FromAngle(angle) * speed;
		}
	}
}
