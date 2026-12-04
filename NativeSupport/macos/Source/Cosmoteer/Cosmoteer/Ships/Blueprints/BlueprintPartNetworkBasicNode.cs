using System;
using Cosmoteer.Ships.Networks;
using Halfling.Events;

namespace Cosmoteer.Ships.Blueprints;

internal class BlueprintPartNetworkBasicNode : BlueprintPartComponent, IPartNetworkRegistrable<BlueprintPart, BlueprintPartComponent>, IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>
{
	public ComponentNode<BlueprintPart, BlueprintPartComponent>? NetworkNode
	{
		get;
		private set
		{
			if (value != field)
			{
				ComponentNode<BlueprintPart, BlueprintPartComponent> oldNode = field;
				field = value;
				NetworkNodeChanged?.Invoke(this, new ValueChangedEventArgs<ComponentNode<BlueprintPart, BlueprintPartComponent>>(oldNode, value));
			}
		}
	}

	public event EventHandler<ValueChangedEventArgs<ComponentNode<BlueprintPart, BlueprintPartComponent>?>>? NetworkNodeChanged;

	public BlueprintPartNetworkBasicNode(PartNetworkBasicNodeRules rules)
		: base(rules)
	{
	}

	public void OnNetworkRegistering(ComponentNode<BlueprintPart, BlueprintPartComponent> node)
	{
		NetworkNode = node;
	}

	public void OnNetworkRegistered()
	{
	}

	public void OnNetworkDeregistered(IShipPartNetworkManager<BlueprintPart, BlueprintPartComponent> network, PartSubnetwork<BlueprintPart, BlueprintPartComponent>? subnetwork)
	{
		NetworkNode = null;
	}

	protected override void OnPartAttached()
	{
		Ship.BlueprintPartNetworks.RequestComponentRegistration(this);
	}

	protected override void OnPartDetaching()
	{
		Ship.BlueprintPartNetworks.RequestComponentDeregistration(this);
	}
}
