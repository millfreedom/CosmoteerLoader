using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Sts a particle's world-relative velocity using a local velocity.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetWorldSpaceVelocity")]
internal class ParticleSetWorldSpaceVelocity : BaseParticleDataUpdater
{
	public override string TypeName => "Set World Space Velocity";

	/// <summary>
	/// Gets or sets the data that stores the converted velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Velocity (Out, Vector2)")]
	public ParticleDataID VelocityOut { get; set; } = ParticleDataID.Allocate("velocity");

	/// <summary>
	/// Gets or sets the local velocity that will be converted to a world velocity.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Local Velocity")]
	public Halfling.Geometry.Vector2 LocalVelocity { get; set; }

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
		System.Numerics.Vector2 v = System.Numerics.Vector2.TransformNormal(LocalVelocity, m);
		System.Numerics.Vector4 vv = new System.Numerics.Vector4(v.X, v.Y, v.X, v.Y);
		System.Numerics.Vector4* velOutData = (System.Numerics.Vector4*)((byte*)state.GetParticleData(VelocityOut, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(System.Numerics.Vector2));
		int halfCount = count / 2;
		for (int i = 0; i < halfCount; i++)
		{
			velOutData[i] = vv;
		}
		for (int j = halfCount * 2; j < count; j++)
		{
			((System.Numerics.Vector2*)velOutData)[j] = v;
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
