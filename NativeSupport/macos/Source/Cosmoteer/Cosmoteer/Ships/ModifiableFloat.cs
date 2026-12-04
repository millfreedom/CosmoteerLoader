using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

internal class ModifiableFloat : ModifiableValue<float>
{
	public ModifiableFloat(float value)
		: base(value)
	{
	}

	[ObjectTextConstructor]
	protected ModifiableFloat(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(s, source, progressTracker, member)
	{
	}

	protected override float ConvertToFloat(float value)
	{
		return value;
	}

	protected override float ConvertFromFloat(float value)
	{
		return value;
	}

	public static implicit operator ModifiableFloat(float value)
	{
		return new ModifiableFloat(value);
	}
}
