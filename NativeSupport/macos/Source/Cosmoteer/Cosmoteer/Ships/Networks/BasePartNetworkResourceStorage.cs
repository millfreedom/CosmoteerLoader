using System;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Events;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Base class for part-networked resource storages that can be used from outside the network. 
/// </summary>
internal abstract class BasePartNetworkResourceStorage : BaseResourceStorage, IPartNetworkRegistrable<Part, PartComponent>, IPartNetworkNodeProvider<Part, PartComponent>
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

	protected BasePartNetworkResourceStorage(BaseResourceStorageRules rules)
		: base(rules)
	{
	}

	public void OnNetworkRegistering(ComponentNode<Part, PartComponent> node)
	{
		NetworkNode = node;
	}

	public abstract void OnNetworkRegistered();

	public void OnNetworkDeregistered(IShipPartNetworkManager<Part, PartComponent> network, PartSubnetwork<Part, PartComponent>? subnetwork)
	{
		ComponentNode<Part, PartComponent> oldNode = NetworkNode;
		NetworkNode = null;
		OnNetworkDeregistered2(network, oldNode);
	}

	protected virtual void OnNetworkDeregistered2(IShipPartNetworkManager<Part, PartComponent> network, ComponentNode<Part, PartComponent> node)
	{
	}

	protected override void OnPartAttached2()
	{
		Ship.PartNetworks.RequestComponentRegistration(this);
	}

	protected override void OnPartDetaching2()
	{
		Ship.PartNetworks.RequestComponentDeregistration(this);
	}
}
