using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NamedValue")]
internal class NamedValueModifier : ValueModifier
{
	[Serialize]
	[PortableHash]
	public ID<float> ValueID;

	public NamedValueModifier(ID<float> valueID)
	{
		ValueID = valueID;
	}

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		if (data.NamedValues == null || !data.NamedValues.TryGetValue(ValueID, out var namedValue))
		{
			return value;
		}
		return GetValue(value, namedValue);
	}
}
