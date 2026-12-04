using System;
using System.Reflection;
using Cosmoteer.Ships;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.ValueCombination;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class ValueCombinerRules
{
	[DefaultSerializer(Order = 0)]
	private class ValueCombinerDeserializer : IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
	{
		public bool CanRead(Type type)
		{
			return type == typeof(ValueCombinerRules);
		}

		public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if (source is OTFieldNode)
			{
				ValueCombineMode mode = s.Read<ValueCombineMode>(source, ReadFlags.None, progressTracker);
				return new SimpleValueCombinerRules
				{
					Mode = mode
				};
			}
			return s.Read<ValueCombinerRules>(source, ReadFlags.SkipCustomDeserializer);
		}
	}

	public abstract float Combine(float a, float b);
}
