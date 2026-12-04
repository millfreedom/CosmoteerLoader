using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "BuffRemap")]
internal class BuffRemapModifier : BuffModifier
{
	[Serialize]
	[PortableHash]
	public Range<float> RemapFrom;

	[Serialize]
	[PortableHash]
	public Range<float> RemapTo;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Clamp = true;

	[ObjectTextConstructor]
	protected BuffRemapModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(serializer, source, progressTracker, member)
	{
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetBuffValue(in data, out var buffValue))
		{
			return value;
		}
		float mapped = (Clamp ? Mathx.Map(buffValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max) : Mathx.UnclampedMap(buffValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max));
		return GetValue(value, mapped);
	}
}
