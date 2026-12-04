using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Converts a particle's rotation from the current node's local coordinates
/// to world-space coordinates.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "RotationToWorldSpace")]
public class ParticleRotationToWorldSpace : BaseParticleDataUpdater
{
	public override string TypeName => "Rotation To World Space";

	/// <summary>
	/// Gets or sets the data that stores the rotation that should be converted to world space.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (In, Float)")]
	public ParticleDataID RotationIn { get; set; } = ParticleDataID.Allocate("rot");

	/// <summary>
	/// Gets or sets the data that stores the converted rotation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Rotation (Out, Float)")]
	public ParticleDataID RotationOut { get; set; } = ParticleDataID.Allocate("rot");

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
		float r = n.WorldRotation;
		Vector4 rv = new Vector4(r, r, r, r);
		Vector4* rotDataIn = (Vector4*)((byte*)state.GetParticleData(RotationIn, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		Vector4* rotDataOut = (Vector4*)((byte*)state.GetParticleData(RotationOut, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		int quarterCount = count / 4;
		for (int i = 0; i < quarterCount; i++)
		{
			rotDataOut[i] = rotDataIn[i] + rv;
		}
		for (int j = quarterCount * 4; j < count; j++)
		{
			((float*)rotDataOut)[j] = ((float*)rotDataIn)[j] + r;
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
