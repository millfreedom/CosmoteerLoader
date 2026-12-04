using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Sets a particle's world-relative location using a local location.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetWorldSpaceLocation")]
internal class ParticleSetWorldSpaceLocation : BaseParticleDataUpdater
{
	public override string TypeName => "Set World Space Location";

	/// <summary>
	/// Gets or sets the data that stores the converted location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Location (Out, Vector2)")]
	public ParticleDataID LocationOut { get; set; } = ParticleDataID.Allocate("location");

	/// <summary>
	/// Gets or sets the local location that will be converted to a world location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Local Location")]
	public Halfling.Geometry.Vector2 LocalLocation { get; set; }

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
		System.Numerics.Vector2 l = System.Numerics.Vector2.Transform(LocalLocation, m);
		System.Numerics.Vector4 lv = new System.Numerics.Vector4(l.X, l.Y, l.X, l.Y);
		System.Numerics.Vector4* locOutData = (System.Numerics.Vector4*)((byte*)state.GetParticleData(LocationOut, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(System.Numerics.Vector2));
		int halfCount = count / 2;
		for (int i = 0; i < halfCount; i++)
		{
			locOutData[i] = lv;
		}
		for (int j = halfCount * 2; j < count; j++)
		{
			((System.Numerics.Vector2*)locOutData)[j] = l;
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
