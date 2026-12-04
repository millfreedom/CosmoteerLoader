using System.Reflection;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusRemap")]
internal class StatusRemapModifier : StatusModifier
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

	/// <summary>
	/// Whether to skip modification when the input value is below the <see cref="F:Cosmoteer.Ships.StatusRemapModifier.RemapFrom" /> range.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreValuesBelowRange;

	/// <summary>
	/// Whether to skip modification when the input value is above the <see cref="F:Cosmoteer.Ships.StatusRemapModifier.RemapFrom" /> range.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreValuesAboveRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Exponent = 1f;

	[ObjectTextConstructor]
	protected StatusRemapModifier(ObjectTextSerializer serializer, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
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
		if ((IgnoreValuesBelowRange && convertedStatusValue < RemapFrom.Min) || (IgnoreValuesAboveRange && convertedStatusValue > RemapFrom.Max))
		{
			return value;
		}
		float combinedValue = BaseStatusValue + convertedStatusValue;
		float mapped;
		if (Exponent.Equals(1f))
		{
			mapped = (Clamp ? Mathx.Map(combinedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max) : Mathx.UnclampedMap(combinedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max));
		}
		else
		{
			mapped = (Clamp ? Mathx.Map(combinedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max, Exponent) : Mathx.UnclampedMap(combinedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max, Exponent));
		}
		return GetValue(value, mapped);
	}
}
