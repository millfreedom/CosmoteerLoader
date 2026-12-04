using Halfling.ObjectText;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores an array of part stat values.
/// </summary>
internal class PartStatValues
{
	public readonly float[] Values;

	public PartStatValues(params float[] values)
	{
		Values = values;
	}

	[ObjectTextConstructor]
	public PartStatValues(ObjectTextSerializer s, IOTNode node)
	{
		if (node is OTFieldNode || node is OTReferenceNode)
		{
			Values = new float[1] { s.Read<float>(node) };
		}
		else
		{
			Values = s.Read<float[]>(node);
		}
	}
}
