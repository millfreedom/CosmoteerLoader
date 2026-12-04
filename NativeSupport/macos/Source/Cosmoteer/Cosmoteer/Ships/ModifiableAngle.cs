using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

internal class ModifiableAngle : ModifiableValue<Angle>
{
	public ModifiableAngle(float value)
		: base((Angle)value)
	{
	}

	public ModifiableAngle(Angle value)
		: base(value)
	{
	}

	[ObjectTextConstructor]
	protected ModifiableAngle(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
		: base(s, source, progressTracker, member)
	{
	}

	protected override float ConvertToFloat(Angle value)
	{
		return value;
	}

	protected override Angle ConvertFromFloat(float value)
	{
		return value;
	}

	public static implicit operator ModifiableAngle(float value)
	{
		return new ModifiableAngle(value);
	}

	public static implicit operator ModifiableAngle(Angle value)
	{
		return new ModifiableAngle(value);
	}
}
