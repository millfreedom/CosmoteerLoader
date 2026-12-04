using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusExponent")]
internal class StatusExponentModifier : StatusModifier
{
	[Serialize]
	[PortableHash]
	public float Exponent;

	[ObjectTextConstructor]
	protected StatusExponentModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(serializer, source, progressTracker, member)
	{
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetStatusInfo(in data, out TStatus statusInfo))
		{
			return value;
		}
		float convertedStatusValue = StatusType.ConvertValueFromRaw(statusInfo.Value, ValueType);
		return GetValue(value, Mathx.Pow(BaseStatusValue + convertedStatusValue, Exponent));
	}
}
