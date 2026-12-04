using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part-network node representing a single networked <see cref="T:Cosmoteer.Ships.IPartComponent`1" />.
/// </summary>
internal class ComponentNode<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	/// <summary>
	/// The active routes with this node as their origin.
	/// </summary>
	public List<NetworkRoute<TPart, TComponent>> OutboundRoutes = new List<NetworkRoute<TPart, TComponent>>();

	/// <summary>
	/// The active routes with this node as their endpoint.
	/// </summary>
	public List<NetworkRoute<TPart, TComponent>> InboundRoutes = new List<NetworkRoute<TPart, TComponent>>();

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Parts.PartComponent" /> that the node represents.
	/// </summary>
	public TComponent Component;

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.PartNode`2" /> containing this node.
	/// </summary>
	public PartNode<TPart, TComponent>? ParentNode;

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.PartSubnetwork`2" /> that this node is a member of.
	/// </summary>
	public PartSubnetwork<TPart, TComponent>? Subnetwork
	{
		get;
		set
		{
			if (field != value)
			{
				PartSubnetwork<TPart, TComponent> oldSubnetwork = field;
				field = value;
				SubnetworkChanged?.Invoke(this, new SubnetworkChangedArgs<TPart, TComponent>(oldSubnetwork));
			}
		}
	}

	/// <summary>
	/// The other subnetworks that this node can access.
	/// </summary>
	public List<PartSubnetwork<TPart, TComponent>> AccessibleSubnetworks { get; } = new List<PartSubnetwork<TPart, TComponent>>();

	/// <summary>
	/// The other subnetworks that this node can be accessed by.
	/// </summary>
	public List<PartSubnetwork<TPart, TComponent>> AccessorSubnetworks { get; } = new List<PartSubnetwork<TPart, TComponent>>();

	public ID<PartComponentRules> ID => Component.Rules.ID;

	public event EventHandler<SubnetworkChangedArgs<TPart, TComponent>>? SubnetworkChanged;

	public ComponentNode(PartNode<TPart, TComponent> parentNode, TComponent component)
	{
		Component = component;
		ParentNode = parentNode;
	}
}
