using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for a single route from one part-network component to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class PartNetworkRouteRules
{
	/// <summary>
	/// The ID of the route's origin component.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Start;

	/// <summary>
	/// The ID of the route's destination component.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> End;

	/// <summary>
	/// The path cost of traversing the route.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float Cost;

	[ObjectTextConstructor]
	public PartNetworkRouteRules(ObjectTextSerializer s, IOTNode node, ProgressTracker? pt)
	{
		if (node is OTListNode listNode)
		{
			if (listNode.Count != 3)
			{
				throw new DeserializeException("List must have a length of 3 to convert to PartNetworkRouteRules.");
			}
			Start = s.ReadFromPath<ID<PartComponentRules>>(listNode, "0");
			End = s.ReadFromPath<ID<PartComponentRules>>(listNode, "1");
			Cost = s.ReadFromPath<float>(listNode, "2");
		}
		else
		{
			s.ReflectiveRead(node, this, forceNoOption: false, pt);
			if (!s.HasPath(node, "Cost") && SerialState.CurrentOperation.TryGetCustomObject("DefaultRouteCost", out object defaultCost))
			{
				Cost = (float)defaultCost;
			}
		}
	}

	public PartNetworkRouteRules(ID<PartComponentRules> start, ID<PartComponentRules> end, float cost)
	{
		Start = start;
		End = end;
		Cost = cost;
	}
}
