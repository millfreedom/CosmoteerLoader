using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;

/// <summary>
/// Creates a Vector2 from 2 input floats.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ConstructVector2")]
internal class ParticleConstructVector2 : BaseParticleDataUpdater
{
	public override string TypeName => "Construct Vector2";

	/// <summary>
	/// Gets or sets the data used for X in the output Vector2.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "X (In, Float)")]
	public ParticleDataID DataXIn { get; set; } = ParticleDataID.Allocate("x");

	/// <summary>
	/// Gets or sets the data used for Y in the output Vector2.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Y (In, Float)")]
	public ParticleDataID DataYIn { get; set; } = ParticleDataID.Allocate("y");

	/// <summary>
	/// Gets or sets the output Vector2.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Combined Output (Out, Vector2)")]
	public ParticleDataID DataOut { get; set; } = ParticleDataID.Allocate("vector2");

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
		float* xData = (float*)state.GetParticleData(DataXIn, ParticleDataType.Float) + startIndex;
		float* yData = (float*)state.GetParticleData(DataYIn, ParticleDataType.Float) + startIndex;
		Vector2* outData = (Vector2*)state.GetParticleData(DataOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			outData[i] = new Vector2(xData[i], yData[i]);
		}
	}
}
