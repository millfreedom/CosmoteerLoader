using Cosmoteer.Data;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts;

[ReflectiveSerialization(Explicit = true)]
internal struct EditorParentPart
{
	[Serialize]
	public ID<PartRules> Parent = default;

	[Serialize(Optional = true)]
	public int SortOrder = 0;

	[ObjectTextConstructor]
	public EditorParentPart(ObjectTextSerializer s, IOTNode node)
	{
		if (node is OTFieldNode)
		{
			Parent = s.Read<ID<PartRules>>(node);
			return;
		}
		if (!(node is OTListNode { Count: var count } l))
		{
			object obj = this;
			s.ReflectiveRead(node, obj);
			this = (EditorParentPart)obj;
			return;
		}
		if ((count < 1 || count > 2) ? true : false)
		{
			throw new DeserializeException($"Expected 1 or 2 items for '{"EditorParentPart"}' but got {l.Count}.");
		}
		Parent = s.ReadFromPath<ID<PartRules>>(l, "0");
		if (l.Count == 2)
		{
			SortOrder = s.ReadFromPath<int>(l, "1");
		}
	}
}
