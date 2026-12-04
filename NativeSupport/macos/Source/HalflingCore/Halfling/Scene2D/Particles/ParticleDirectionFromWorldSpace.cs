using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Particles;
using Halfling.Particles.Updaters;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Converts a direction vector from world space to local space. 
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "DirectionFromWorldSpace")]
internal class ParticleDirectionFromWorldSpace : BaseParticleDataUpdater
{
	public override string TypeName => "Direction From World Space";

	[Serialize(Optional = true)]
	[Editable(Name = "World Direction (In, Vector2)")]
	public ParticleDataID DirectionIn { get; set; } = ParticleDataID.Allocate("direction_world");

	[Serialize(Optional = true)]
	[Editable(Name = "Local Direction (Out, Vector2)")]
	public ParticleDataID DirectionOut { get; set; } = ParticleDataID.Allocate("direction_local");

	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		Vector2* inputData = (Vector2*)state.GetParticleData(DirectionIn, ParticleDataType.Vector2) + startIndex;
		Vector2* outputData = (Vector2*)state.GetParticleData(DirectionOut, ParticleDataType.Vector2) + startIndex;
		SceneNode node = DataStack.Get<SceneNode>();
		Matrix4x4 worldToLocal = Matrix4x4.Transpose(node.InverseWorldTransform);
		Vector2 local = Vector2.TransformNormal(*inputData, worldToLocal);
		for (int i = 0; i < count; i++)
		{
			outputData[i] = local;
		}
	}
}
