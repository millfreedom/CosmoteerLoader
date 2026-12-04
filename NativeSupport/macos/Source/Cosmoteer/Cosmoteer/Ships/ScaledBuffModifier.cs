using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ScaledBuff")]
internal class ScaledBuffModifier : BuffModifier
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float Scale = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Exponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Basis;

	[ObjectTextConstructor]
	protected ScaledBuffModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(serializer, source, progressTracker, member)
	{
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetBuffValue(in data, out var buffValue))
		{
			return value;
		}
		float scaled = (buffValue - Basis) * Scale + Basis;
		float adjustedBuffValue = Mathx.Pow(scaled, Exponent);
		return GetValue(value, adjustedBuffValue);
	}
}
