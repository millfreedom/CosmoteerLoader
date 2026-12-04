using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that provides output-only access to connected part-network resource sources.
/// </summary>
internal class PartNetworkResourceOutput : BasePartNetworkResourceStorage
{
	private ISubnetworkResourceSourceQueryResult? _subnetworkSources;

	private bool _suppressResourcesChanged;

	public new PartNetworkResourceOutputRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkResourceOutputRules>(base.Rules);
		}
	}

	public override int Resources
	{
		get
		{
			return _subnetworkSources?.AvailableResources ?? 0;
		}
		set
		{
			AddResources(value - Resources);
		}
	}

	public override int MaxResources => _subnetworkSources?.MaxResources ?? 0;

	public override event EventHandler<EventArgs>? MaxResourcesChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	public PartNetworkResourceOutput(PartNetworkResourceOutputRules rules)
		: base(rules)
	{
	}

	public override void AddResources(int amount)
	{
		_subnetworkSources?.PullResources(-amount, Rules.Mode, Rand);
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
		if (_subnetworkSources != null)
		{
			_subnetworkSources.AvailableResourcesChanged -= OnSourceAvailableResourcesChanged;
		}
		_subnetworkSources = null;
	}

	private void OnSubnetworkChanged(object? sender, EventArgs e)
	{
		OnSubnetworkChanged();
	}

	private void OnSubnetworkChanged()
	{
		if (_subnetworkSources != null)
		{
			_subnetworkSources.AvailableResourcesChanged -= OnSourceAvailableResourcesChanged;
		}
		PartSubnetwork<Part, PartComponent> subnet = NetworkNode?.Subnetwork;
		if (subnet != null)
		{
			_subnetworkSources = subnet.Queries.QueryResourceSources(new PartNetworkResourceQuery(ResourceType, Rules.NetworkFilter));
			_subnetworkSources.AvailableResourcesChanged += OnSourceAvailableResourcesChanged;
		}
		OnSourceAvailableResourcesChanged(null, EventArgs.Empty);
	}

	private void OnSourceAvailableResourcesChanged(object? sender, EventArgs e)
	{
		if (!_suppressResourcesChanged)
		{
			OnResourcesChanged();
		}
	}
}
