using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class StatusResistance
{
	[Serialize(Optional = true)]
	public Range<ModifiableFloat> Value = new Range<ModifiableFloat>(0f);

	[Serialize(Optional = true)]
	public Range<ModifiableFloat> Duration = new Range<ModifiableFloat>(0f);

	[ObjectTextConstructor]
	protected StatusResistance(ObjectTextSerializer serializer, IOTNode source)
	{
		if (!(source is OTFieldNode))
		{
			if (source is OTListNode)
			{
				Value = serializer.Read<Range<ModifiableFloat>>(source);
				Duration = Value;
			}
			else
			{
				serializer.ReflectiveRead(source, this);
			}
		}
		else
		{
			Value = serializer.Read<ModifiableFloat>(source);
			Duration = Value;
		}
	}

	public (float value, float duration) GetResistances(Part part)
	{
		float value = Mathx.Lerp(Value.Min.GetValue(part, 1f), Value.Max.GetValue(part, 1f), part.DamageFraction);
		float duration = Mathx.Lerp(Duration.Min.GetValue(part, 1f), Duration.Max.GetValue(part, 1f), part.DamageFraction);
		return (value: value, duration: duration);
	}
}
