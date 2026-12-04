using System.ComponentModel;
using Cosmoteer.Ships;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.ValueCombination;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SimpleValueCombinerRules : ValueCombinerRules
{
	[Serialize]
	[PortableHash]
	public ValueCombineMode Mode;

	public override float Combine(float a, float b)
	{
		return Mode switch
		{
			ValueCombineMode.Max => Mathx.Max(a, b), 
			ValueCombineMode.Min => Mathx.Min(a, b), 
			ValueCombineMode.Add => a + b, 
			ValueCombineMode.Multiply => a * b, 
			_ => throw new InvalidEnumArgumentException("Mode"), 
		};
	}
}
