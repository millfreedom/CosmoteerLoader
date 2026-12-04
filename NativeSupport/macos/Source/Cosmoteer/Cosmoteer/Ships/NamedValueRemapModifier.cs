using Cosmoteer.Data;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NamedValueRemap")]
internal class NamedValueRemapModifier(ID<float> valueID) : NamedValueModifier(valueID)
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

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (data.NamedValues == null || !data.NamedValues.TryGetValue(ValueID, out var namedValue))
		{
			return value;
		}
		float mapped = (Clamp ? Mathx.Map(namedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max) : Mathx.UnclampedMap(namedValue, RemapFrom.Min, RemapFrom.Max, RemapTo.Min, RemapTo.Max));
		return GetValue(value, mapped);
	}
}
