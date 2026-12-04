using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that combines all triggers within its part-network that match its criteria.
/// </summary>
internal class PartNetworkTriggerReceiver : BasePartNetworkComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private ISubnetworkTriggerQueryResult? _subnetworkTriggers;

	public new PartNetworkTriggerReceiverRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkTriggerReceiverRules>(base.Rules);
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartNetworkTriggerReceiver(PartNetworkTriggerReceiverRules rules)
		: base(rules)
	{
	}

	public override void OnNetworkRegistered()
	{
		NetworkNode.SubnetworkChanged += OnSubnetworkChanged;
		if (NetworkNode.Subnetwork != null)
		{
			OnSubnetworkChanged();
		}
	}

	protected override void OnNetworkDeregistered2(IShipPartNetworkManager<Part, PartComponent> network, ComponentNode<Part, PartComponent> node)
	{
		node.SubnetworkChanged -= OnSubnetworkChanged;
		if (_subnetworkTriggers != null)
		{
			_subnetworkTriggers.Triggered -= OnSubnetworkTriggered;
			_subnetworkTriggers = null;
		}
	}

	private void OnSubnetworkChanged(object? _, EventArgs __)
	{
		OnSubnetworkChanged();
	}

	private void OnSubnetworkChanged()
	{
		if (_subnetworkTriggers != null)
		{
			_subnetworkTriggers.Triggered -= OnSubnetworkTriggered;
		}
		PartSubnetwork<Part, PartComponent> subnet = NetworkNode?.Subnetwork;
		if (subnet != null)
		{
			_subnetworkTriggers = subnet.Queries.QueryTriggers(new PartNetworkTriggerQuery(Rules.NetworkFilter));
			_subnetworkTriggers.Triggered += OnSubnetworkTriggered;
		}
	}

	private void OnSubnetworkTriggered(object? sender, TriggerEventArgs e)
	{
		Triggered?.Invoke(this, e);
	}
}
