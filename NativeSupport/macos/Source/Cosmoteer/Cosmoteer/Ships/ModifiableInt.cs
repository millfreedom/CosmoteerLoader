using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

internal class ModifiableInt : ModifiableValue<int>
{
	public ModifiableInt(float value)
		: base((int)value)
	{
	}

	[ObjectTextConstructor]
	protected ModifiableInt(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(s, source, progressTracker, member)
	{
	}

	protected override float ConvertToFloat(int value)
	{
		return value;
	}

	protected override int ConvertFromFloat(float value)
	{
		return (int)value;
	}

	public static implicit operator ModifiableInt(float value)
	{
		return new ModifiableInt(value);
	}
}
