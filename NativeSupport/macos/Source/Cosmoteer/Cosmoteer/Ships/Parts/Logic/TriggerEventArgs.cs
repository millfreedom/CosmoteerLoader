using System;

namespace Cosmoteer.Ships.Parts.Logic;

public class TriggerEventArgs(float value) : EventArgs
{
	public float Value { get; } = value;

	public static TriggerEventArgs Default => new TriggerEventArgs(0f);

	public static implicit operator TriggerEventArgs(float value)
	{
		return new TriggerEventArgs(value);
	}
}
