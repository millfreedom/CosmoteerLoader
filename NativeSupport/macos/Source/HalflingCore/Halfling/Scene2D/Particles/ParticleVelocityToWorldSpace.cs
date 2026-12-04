using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Converts a particle's velocity from the current node's local coordinates
/// to world-space coordinates.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "VelocityToWorldSpace")]
public class ParticleVelocityToWorldSpace : BaseParticleDataUpdater
{
	public override string TypeName => "Velocity To World Space";

	/// <summary>
	/// Gets or sets the data that stores the velocity that should be converted to world space.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (In, Vector2)")]
	public ParticleDataID VelocityIn { get; set; } = ParticleDataID.Allocate("velocity");

	/// <summary>
	/// Gets or sets the data that stores the converted velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (Out, Vector2)")]
	public ParticleDataID VelocityOut { get; set; } = ParticleDataID.Allocate("velocity");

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
		SceneNode n = DataStack.Get<SceneNode>();
		Matrix4x4 m = Matrix4x4.Transpose(n.WorldTransform);
		Vector2* velInData = (Vector2*)state.GetParticleData(VelocityIn, ParticleDataType.Vector2) + startIndex;
		Vector2* velOutData = (Vector2*)state.GetParticleData(VelocityOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			velOutData[i] = Vector2.TransformNormal(velInData[i], m);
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
