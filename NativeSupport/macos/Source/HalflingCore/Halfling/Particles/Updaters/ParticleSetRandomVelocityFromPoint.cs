using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Initializes the velocities of particles away from a particular point.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetRandomVelocityFromPoint")]
public class ParticleSetRandomVelocityFromPoint : BaseParticleDataUpdater
{
	public override string TypeName => "Random Velocity From Point";

	/// <summary>
	/// Gets or sets the data that stores the particle locations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (In, Vector2)")]
	public ParticleDataID LocationIn { get; set; } = ParticleDataID.Allocate("location");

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
	/// Gets or sets the point away from which particles will fly.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Away From Point")]
	public Vector2 AwayFromPoint { get; set; }

	/// <summary>
	/// Gets or sets whether the AwayFromPoint should be converted to world-space before the velocity is calculated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Convert Point To World Space")]
	public bool ConvertPointToWorldSpace { get; set; }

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
		Vector2* velData = (Vector2*)state.GetParticleData(VelocityOut, ParticleDataType.Vector2) + startIndex;
		Vector2 awayFromPoint;
		if (ConvertPointToWorldSpace)
		{
			SceneNode n = DataStack.Get<SceneNode>();
			awayFromPoint = n.TransformPointToWorld(AwayFromPoint);
		}
		else
		{
			awayFromPoint = AwayFromPoint;
		}
		for (int i = 0; i < count; i++)
		{
			float speed = rand.Single(Speed);
			velData[i] = (locData[i] - awayFromPoint).Normalize() * speed;
		}
	}
}
