using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ScaledStatusExponent")]
internal class ScaledStatusExponentModifier : StatusExponentModifier
{
	[Serialize]
	[PortableHash]
	public float Scale;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Basis;

	[ObjectTextConstructor]
	protected ScaledStatusExponentModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(serializer, source, progressTracker, member)
	{
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetStatusInfo(in data, out TStatus statusInfo))
		{
			return value;
		}
		float scaled = (statusInfo.Value - Basis) * Scale + Basis;
		float converted = StatusType.ConvertValueFromRaw(BaseStatusValue + scaled, ValueType);
		return GetValue(value, Mathx.Pow(converted, Exponent));
	}
}
