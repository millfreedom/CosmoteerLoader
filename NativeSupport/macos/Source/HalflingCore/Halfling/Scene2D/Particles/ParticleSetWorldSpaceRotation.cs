using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Sets a particle's world-relative rotation using a local rotation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetWorldSpaceRotation")]
internal class ParticleSetWorldSpaceRotation : BaseParticleDataUpdater
{
	public override string TypeName => "Set World Space Rotation";

	/// <summary>
	/// Gets or sets the data that stores the converted rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (Out, Float)")]
	public ParticleDataID RotationOut { get; set; } = ParticleDataID.Allocate("rot");

	/// <summary>
	/// Gets or sets the local rotation that will be converted to a world rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Local Rotation")]
	public Direction LocalRotation { get; set; }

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
		float r = (float)LocalRotation + n.WorldRotation;
		System.Numerics.Vector4 rv = new System.Numerics.Vector4(r, r, r, r);
		System.Numerics.Vector4* rotDataOut = (System.Numerics.Vector4*)((byte*)state.GetParticleData(RotationOut, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		int quarterCount = count / 4;
		for (int i = 0; i < quarterCount; i++)
		{
			rotDataOut[i] = rv;
		}
		for (int j = quarterCount * 4; j < count; j++)
		{
			((float*)rotDataOut)[j] = r;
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
