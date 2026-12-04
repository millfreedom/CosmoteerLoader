using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusToggledRange")]
internal class StatusToggledRangeModifier : StatusModifier
{
	[Serialize]
	[PortableHash]
	public Range<float> AffectedValueRange;

	[Serialize]
	[PortableHash]
	public float InsideRangeValue;

	[Serialize]
	[PortableHash]
	public float OutsideRangeValue;

	[ObjectTextConstructor]
	protected StatusToggledRangeModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(serializer, source, progressTracker, member)
	{
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (!TryGetStatusInfo(in data, out TStatus statusInfo))
		{
			return value;
		}
		float modifier = (_IsInRange(statusInfo.Value) ? InsideRangeValue : OutsideRangeValue);
		return GetValue(value, modifier);
		bool _IsInRange(float statusValue)
		{
			if (AffectedValueRange.Min <= statusValue)
			{
				return statusValue <= AffectedValueRange.Max;
			}
			return false;
		}
	}
}
