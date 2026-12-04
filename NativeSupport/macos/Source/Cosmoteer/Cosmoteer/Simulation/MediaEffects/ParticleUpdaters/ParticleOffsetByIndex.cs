using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Offsets a particle value by a multiple of its index.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "OffsetByIndex")]
public class ParticleOffsetByIndex : BaseParticleDataUpdater
{
	public override string TypeName => "Offset By Index";

	/// <summary>
	/// Gets or sets the data that will be offset based upon the index.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Data (In/Out, Float)")]
	public ParticleDataID DataInOut { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets the index that will be used to offset the data.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Index (In)")]
	public ParticleDataID IndexIn { get; set; } = ParticleDataID.Allocate("index");

	/// <summary>
	/// Gets or sets the offset that will be multiplied with the particle's index.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float Offset { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the value by which the index will be modulo'ed before being multiplied with Offset.
	/// Use 0 to disable.
	/// </summary>
	[Serialize(Optional = true, AlternateAliases = new string[] { "Count" })]
	[Editable]
	public int Modulus { get; set; } = 2;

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
		int* indexData = (int*)state.GetParticleData(IndexIn, ParticleDataType.Int) + startIndex;
		float* valueData = (float*)state.GetParticleData(DataInOut, ParticleDataType.Float) + startIndex;
		for (int i = 0; i < count; i++)
		{
			float var = valueData[i];
			int index = indexData[i];
			index %= Modulus;
			valueData[i] = var + (float)index * Offset;
		}
	}
}
