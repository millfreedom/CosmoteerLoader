using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Statuses;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "Status")]
internal class StatusModifier : ValueModifier
{
	[PortableHash]
	public StatusType StatusType;

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueType ValueType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float BaseStatusValue;

	public StatusModifier(ID<StatusType> statusTypeId)
	{
		StatusType = null;
		Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeId, OnStatusResolved);
	}

	[ObjectTextConstructor]
	protected StatusModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		serializer.ReflectiveRead(source, this, forceNoOption: false, progressTracker, member);
		ID<StatusType> statusTypeID = serializer.ReadFromPath<ID<StatusType>>(source, "StatusType");
		StatusType = null;
		Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeID, OnStatusResolved);
	}

	private void OnStatusResolved(StatusType statusType)
	{
		StatusType = statusType;
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (data.Statuses == null || !data.Statuses.TryGetValue(StatusType, out TStatus statusInfo) || !statusInfo.IsValueValid)
		{
			return value;
		}
		float convertedStatusValue = StatusType.ConvertValueFromRaw(statusInfo.Value, ValueType);
		return GetValue(value, BaseStatusValue + convertedStatusValue);
	}

	protected bool TryGetStatusInfo<TStatus>(in ValueModificationData<TStatus> data, [NotNullWhen(true)] out TStatus? statusInfo) where TStatus : IConditionalValueSource<float>
	{
		if (data.Statuses != null && data.Statuses.TryGetValue(StatusType, out statusInfo) && statusInfo.IsValueValid)
		{
			return true;
		}
		statusInfo = default;
		return false;
	}
}
