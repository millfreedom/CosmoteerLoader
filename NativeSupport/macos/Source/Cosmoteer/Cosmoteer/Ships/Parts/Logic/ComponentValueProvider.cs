using System;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

[ReflectiveSerialization(Explicit = true)]
internal class ComponentValueProvider : IComponentValueProvider
{
	[Serialize(Optional = true)]
	public float Value
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler<EventArgs>? ValueChanged;
}
