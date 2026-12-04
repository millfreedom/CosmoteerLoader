using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Modes;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct StatusFactors
{
	[Serialize(Optional = true, DefaultValue = 1)]
	[PortableHash]
	public float Chance;

	[Serialize(Optional = true, DefaultValue = 1)]
	[PortableHash]
	public float Value;

	public StatusFactors()
	{
		Chance = 1f;
		Value = 1f;
	}

	public StatusFactors(float chance, float value)
	{
		Chance = chance;
		Value = value;
	}

	[ObjectTextConstructor]
	private StatusFactors(ObjectTextSerializer serializer, IOTNode node)
	{
		Chance = 0f;
		Value = 0f;
		if (!(node is OTListNode listNode))
		{
			if (node is OTFieldNode fieldNode)
			{
				Chance = serializer.Read<float>(fieldNode);
				Value = Chance;
			}
			else
			{
				serializer.ReflectiveRead(node, this);
			}
		}
		else
		{
			DeserializeFromList(serializer, listNode);
		}
	}

	private void DeserializeFromList(ObjectTextSerializer serializer, OTListNode listNode)
	{
		switch (listNode.Count)
		{
		case 1:
			Chance = serializer.ReadFromPath<float>(listNode, "0");
			break;
		case 2:
			Chance = serializer.ReadFromPath<float>(listNode, "0");
			Value = serializer.ReadFromPath<float>(listNode, "1");
			break;
		default:
			throw new DeserializeException($"The list representing a set of status factors must contain only 1 or 2 items. (had {listNode.Count} items)");
		}
	}
}
