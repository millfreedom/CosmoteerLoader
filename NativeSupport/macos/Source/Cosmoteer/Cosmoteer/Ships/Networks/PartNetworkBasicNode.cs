using System;
using Cosmoteer.Ships.Parts;
using Halfling.Events;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that serves as an otherwise functionless part-network node for routing.
/// </summary>
internal class PartNetworkBasicNode : PartComponent, IPartNetworkRegistrable<Part, PartComponent>, IPartNetworkNodeProvider<Part, PartComponent>
{
	public ComponentNode<Part, PartComponent>? NetworkNode
	{
		get;
		private set
		{
			if (value != field)
			{
				ComponentNode<Part, PartComponent> oldNode = field;
				field = value;
				NetworkNodeChanged?.Invoke(this, new ValueChangedEventArgs<ComponentNode<Part, PartComponent>>(oldNode, value));
			}
		}
	}

	public event EventHandler<ValueChangedEventArgs<ComponentNode<Part, PartComponent>?>>? NetworkNodeChanged;

	public PartNetworkBasicNode(PartNetworkBasicNodeRules rules)
		: base(rules)
	{
	}

	public void OnNetworkRegistering(ComponentNode<Part, PartComponent> node)
	{
		NetworkNode = node;
	}

	public void OnNetworkRegistered()
	{
	}

	public void OnNetworkDeregistered(IShipPartNetworkManager<Part, PartComponent> network, PartSubnetwork<Part, PartComponent>? subnetwork)
	{
		NetworkNode = null;
	}

	protected override void OnPartAttached()
	{
		Ship.PartNetworks.RequestComponentRegistration(this);
	}

	protected override void OnPartDetaching()
	{
		Ship.PartNetworks.RequestComponentDeregistration(this);
	}
}
