using System.Reflection;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Rules for in-game media effects using an <see cref="T:Cosmoteer.Simulation.MediaEffects.ICustomEffectShape" />.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StatusCustomShapeEffectRules
{
	/// <summary>
	/// The status value conversion type, if any, to return as the value of <see cref="M:Cosmoteer.Simulation.MediaEffects.ICustomEffectShape.GetRandomPointAndValue(Halfling.Random.Rand)" />.
	/// </summary>
	[Serialize(Optional = true)]
	public StatusValueType? StatusValueToEffectValueType;

	/// <summary>
	/// The value that the status' rect size is multiplied by when retrieving a random point for particle spawning. 
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 RectSizeFactor = new Vector2(1f);

	[Serialize]
	public MultiMediaEffectRules Effects;

	[ObjectTextConstructor]
	protected StatusCustomShapeEffectRules(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTListNode)
		{
			Effects = serializer.Read<MultiMediaEffectRules>(source, ReadFlags.None, null, member);
		}
		else
		{
			serializer.ReflectiveRead(source, this, forceNoOption: false, progressTracker, member);
		}
	}
}
