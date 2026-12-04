using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

internal static class PartSubnetworkBuilder<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private class Context(IDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions) : IDisposable
	{
		public readonly TempQueue<PartSubnetworkFoundNode<TPart, TComponent>> NodeQueue = TempQueue<PartSubnetworkFoundNode<TPart, TComponent>>.Alloc();

		public readonly IDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> Promotions = promotions;

		public readonly TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> AdjacentNodeAccessTypes = TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags>.Alloc();

		/// <summary>
		/// Records a node promotion to <paramref name="accessType" />, or does nothing if the current access type is more permissive.
		/// </summary>
		/// <returns>Whether the node was promoted to a more permissive access type.</returns>
		public virtual bool Promote(ComponentNode<TPart, TComponent> node, SubnetworkNodeAccessFlags accessType)
		{
			if (!Promotions.TryGetValue(node, out var promotion))
			{
				Promotions[node] = new SubnetworkNodePromotion((SubnetworkNodeAccessFlags)0, accessType);
				return true;
			}
			return UpdatePromotion(node, promotion, accessType);
		}

		protected bool UpdatePromotion(ComponentNode<TPart, TComponent> node, SubnetworkNodePromotion promotion, SubnetworkNodeAccessFlags access)
		{
			SubnetworkNodeAccessFlags combinedAccess = promotion.AccessFlags | access;
			if (promotion.AccessFlags == combinedAccess)
			{
				return false;
			}
			promotion.AccessFlags = combinedAccess;
			Promotions[node] = promotion;
			return true;
		}

		public void Dispose()
		{
			NodeQueue.Dispose();
			AdjacentNodeAccessTypes.Dispose();
		}
	}

	private class ExtensionContext(IDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions, IReadOnlyDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> existingNodes) : Context(promotions)
	{
		public readonly IReadOnlyDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> ExistingNodes = existingNodes;

		public override bool Promote(ComponentNode<TPart, TComponent> node, SubnetworkNodeAccessFlags accessType)
		{
			if (Promotions.TryGetValue(node, out var promotion))
			{
				return UpdatePromotion(node, promotion, accessType);
			}
			if (ExistingNodes.TryGetValue(node, out var existingFlags))
			{
				return UpdatePromotion(node, new SubnetworkNodePromotion(existingFlags, existingFlags), accessType);
			}
			Promotions[node] = new SubnetworkNodePromotion((SubnetworkNodeAccessFlags)0, accessType);
			return true;
		}
	}

	/// <summary>
	/// Returns information on all nodes that connect to an <paramref name="origin" /> node.
	/// </summary>
	public static TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> BuildFrom(ComponentNode<TPart, TComponent> origin)
	{
		TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> results = TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion>.Alloc();
		using Context context = new Context(results);
		context.NodeQueue.Enqueue(new PartSubnetworkFoundNode<TPart, TComponent>(origin, SubnetworkNodeAccessFlags.InboundOutbound));
		context.Promote(origin, SubnetworkNodeAccessFlags.InboundOutbound);
		ProcessQueue(context);
		return results;
	}

	/// <summary>
	/// Updates and extends connectivity information for a set of <paramref name="existingNodes" /> by exploring from a collection of <paramref name="origins" />
	/// contained within <paramref name="existingNodes" />. 
	/// </summary>
	public static TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> Extend(IEnumerable<ComponentNode<TPart, TComponent>> origins, IReadOnlyDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> existingNodes)
	{
		TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> results = TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion>.Alloc();
		using ExtensionContext context = new ExtensionContext(results, existingNodes);
		foreach (ComponentNode<TPart, TComponent> node in origins)
		{
			SubnetworkNodeAccessFlags accessFlags = existingNodes[node];
			if (accessFlags == SubnetworkNodeAccessFlags.InboundOutbound)
			{
				context.NodeQueue.Enqueue(new PartSubnetworkFoundNode<TPart, TComponent>(node, existingNodes[node]));
			}
		}
		ProcessQueue(context);
		return results;
	}

	private static void ProcessQueue<T>(T context) where T : Context
	{
		PartSubnetworkFoundNode<TPart, TComponent> currentNode;
		while (context.NodeQueue.TryDequeue(out currentNode))
		{
			PopulateAdjacentNodeAccessTypes(context, currentNode);
			foreach (var (adjacentNode, accessType) in context.AdjacentNodeAccessTypes)
			{
				if (context.Promote(adjacentNode, accessType) && accessType == SubnetworkNodeAccessFlags.InboundOutbound)
				{
					context.NodeQueue.Enqueue(new PartSubnetworkFoundNode<TPart, TComponent>(adjacentNode, accessType));
				}
			}
		}
	}

	private static void PopulateAdjacentNodeAccessTypes(Context context, PartSubnetworkFoundNode<TPart, TComponent> node)
	{
		context.AdjacentNodeAccessTypes.Clear();
		if (node.AccessFlags.HasFlag(SubnetworkNodeAccessFlags.Outbound))
		{
			foreach (NetworkRoute<TPart, TComponent> outboundRoute in node.Node.OutboundRoutes)
			{
				ComponentNode<TPart, TComponent> otherNode = outboundRoute.Endpoint;
				context.AdjacentNodeAccessTypes[otherNode] = SubnetworkNodeAccessFlags.Outbound;
			}
		}
		if (!node.AccessFlags.HasFlag(SubnetworkNodeAccessFlags.Inbound))
		{
			return;
		}
		foreach (NetworkRoute<TPart, TComponent> inboundRoute in node.Node.InboundRoutes)
		{
			ComponentNode<TPart, TComponent> otherNode2 = inboundRoute.Origin;
			if (context.AdjacentNodeAccessTypes.TryGetValue(otherNode2, out var accessType))
			{
				if (accessType == SubnetworkNodeAccessFlags.Outbound)
				{
					context.AdjacentNodeAccessTypes[otherNode2] = accessType | SubnetworkNodeAccessFlags.InboundOutbound;
				}
			}
			else
			{
				context.AdjacentNodeAccessTypes[otherNode2] = SubnetworkNodeAccessFlags.Inbound;
			}
		}
	}
}
