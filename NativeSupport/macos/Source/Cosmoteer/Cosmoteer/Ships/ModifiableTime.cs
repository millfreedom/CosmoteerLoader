using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer.Ships;

internal class ModifiableTime : ModifiableValue<Time>
{
	public ModifiableTime(float value)
		: base((Time)value)
	{
	}

	public ModifiableTime(Time value)
		: base(value)
	{
	}

	[ObjectTextConstructor]
	protected ModifiableTime(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(s, source, progressTracker, member)
	{
	}

	protected override float ConvertToFloat(Time value)
	{
		return value;
	}

	protected override Time ConvertFromFloat(float value)
	{
		return value;
	}

	public static implicit operator ModifiableTime(float value)
	{
		return new ModifiableTime(value);
	}

	public static implicit operator ModifiableTime(Time value)
	{
		return new ModifiableTime(value);
	}
}
