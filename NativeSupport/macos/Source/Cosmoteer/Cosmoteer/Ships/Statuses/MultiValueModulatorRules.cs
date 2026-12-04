using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class MultiValueModulatorRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ContinueAfterFirstModulation;

	[Serialize]
	[PortableHash]
	public ValueModulatorRules[] Modulators;

	public float ModulateValue(ValueModulationData data)
	{
		ValueModulatorRules[] modulators = Modulators;
		foreach (ValueModulatorRules modulator in modulators)
		{
			if (modulator.IsValidFor(in data))
			{
				data.Value = modulator.ModulateValue(in data);
				if (!ContinueAfterFirstModulation)
				{
					break;
				}
			}
		}
		return data.Value;
	}
}
