using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Rotates a vector by a random amount.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "RotateVectorRandom")]
internal class ParticleRotateVectorRandom : BaseParticleDataUpdater
{
	public override string TypeName => "Rotate Vector Random";

	[Serialize(Optional = true)]
	[Editable(Name = "Vector (In, Vector2)")]
	public ParticleDataID VectorIn { get; set; } = ParticleDataID.Allocate("vector_in");

	[Serialize(Optional = true)]
	[Editable(Name = "Rotated (Out, Vector2)")]
	public ParticleDataID VectorOut { get; set; } = ParticleDataID.Allocate("rotated_vector");

	[Serialize(Optional = true)]
	[Editable]
	public Range<Angle> Rotation { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Vector2 Origin { get; set; }

	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		Vector2* inputData = (Vector2*)state.GetParticleData(VectorIn, ParticleDataType.Vector2) + startIndex;
		Vector2* outputData = (Vector2*)state.GetParticleData(VectorOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			Angle a = rand.Angle(Rotation);
			outputData[i] = inputData[i].RotateAround(Origin, a);
		}
	}
}
