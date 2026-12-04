using System;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Halfling.Events;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Base class for Part-Network registered blueprint components.
/// </summary>
internal abstract class BaseBlueprintPartNetworkComponent : BlueprintPartComponent, IPartNetworkRegistrable<BlueprintPart, BlueprintPartComponent>, IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>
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

	protected BaseBlueprintPartNetworkComponent(PartComponentRules rules)
		: base(rules)
	{
	}

	public void OnNetworkRegistering(ComponentNode<BlueprintPart, BlueprintPartComponent> node)
	{
		NetworkNode = node;
	}

	public virtual void OnNetworkRegistered()
	{
	}

	public void OnNetworkDeregistered(IShipPartNetworkManager<BlueprintPart, BlueprintPartComponent> network, PartSubnetwork<BlueprintPart, BlueprintPartComponent>? subnetwork)
	{
		ComponentNode<BlueprintPart, BlueprintPartComponent> oldNode = NetworkNode;
		NetworkNode = null;
		OnNetworkDeregistered2(network, oldNode);
	}

	protected sealed override void OnPartAttached()
	{
		Ship.BlueprintPartNetworks.RequestComponentRegistration(this);
		OnPartAttached2();
	}

	protected virtual void OnPartAttached2()
	{
	}

	protected sealed override void OnPartDetaching()
	{
		Ship.BlueprintPartNetworks.RequestComponentDeregistration(this);
		OnPartDetaching2();
	}

	protected virtual void OnPartDetaching2()
	{
	}

	protected virtual void OnNetworkDeregistered2(IShipPartNetworkManager<BlueprintPart, BlueprintPartComponent> network, ComponentNode<BlueprintPart, BlueprintPartComponent> node)
	{
	}
}
