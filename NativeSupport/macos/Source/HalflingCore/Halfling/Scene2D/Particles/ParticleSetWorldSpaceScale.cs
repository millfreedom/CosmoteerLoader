using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Sets a particle's world-space scale using a local scale.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetWorldSpaceScale")]
internal class ParticleSetWorldSpaceScale : BaseParticleDataUpdater
{
	public override string TypeName => "Set World Space Scale";

	/// <summary>
	/// Gets or sets the data that stores the converted location.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Scale (Out, Float)")]
	public ParticleDataID ScaleOut { get; set; } = ParticleDataID.Allocate("scale");

	/// <summary>
	/// Gets or sets the local scale that will be converted to a world scale.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Local Scale")]
	public float LocalScale { get; set; } = 1f;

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
		float s = n.WorldUniformScale * LocalScale;
		Vector4 sv = new Vector4(s, s, s, s);
		Vector4* scaleOutData = (Vector4*)((byte*)state.GetParticleData(ScaleOut, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		int quarterCount = count / 4;
		for (int i = 0; i < quarterCount; i++)
		{
			scaleOutData[i] = sv;
		}
		for (int j = quarterCount * 4; j < count; j++)
		{
			((float*)scaleOutData)[j] = s;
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
