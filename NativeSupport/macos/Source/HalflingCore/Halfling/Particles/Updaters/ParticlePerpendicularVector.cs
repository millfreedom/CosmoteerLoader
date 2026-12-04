using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Outputs a vector perpendicular to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "PerpendicularVector")]
internal class ParticlePerpendicularVector : BaseParticleDataUpdater
{
	public override string TypeName => "Get Perpendicular Vector";

	[Serialize(Optional = true)]
	[Editable(Name = "Vector (In, Vector2)")]
	public ParticleDataID VectorIn { get; set; } = ParticleDataID.Allocate("vector_in");

	[Serialize(Optional = true)]
	[Editable(Name = "Perpendicular (Out, Vector2)")]
	public ParticleDataID VectorOut { get; set; } = ParticleDataID.Allocate("perpendicular");

	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		Vector2* inputData = (Vector2*)state.GetParticleData(VectorIn, ParticleDataType.Vector2) + startIndex;
		Vector2* outputData = (Vector2*)state.GetParticleData(VectorOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			outputData[i] = inputData[i].Perp();
		}
	}
}
