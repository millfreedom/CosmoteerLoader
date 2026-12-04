using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;
using Halfling;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that provides input-only access to connected part-network resource sinks.
/// </summary>
internal class PartNetworkResourceInput : BasePartNetworkResourceStorage
{
	private ISubnetworkResourceSinkQueryResult? _subnetworkSinks;

	private bool _suppressResourcesChanged;

	public new PartNetworkResourceInputRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkResourceInputRules>(base.Rules);
		}
	}

	public override int Resources
	{
		get
		{
			return (_subnetworkSinks?.TotalCapacity - _subnetworkSinks?.AvailableCapacity).GetValueOrDefault();
		}
		set
		{
			AddResources(value - Resources);
		}
	}

	public override int MaxResources => _subnetworkSinks?.TotalCapacity ?? 0;

	public override int ResourcesReadyToUse => 0;

	/// <remarks>Lerps <see cref="F:Cosmoteer.Ships.Parts.Resources.BaseResourceStorageRules.ProvidedValueRange" /> by the fraction of remaining capacity.</remarks>
	public override float Value => Mathx.Lerp(Rules.ProvidedValueRange, (MaxResources == 0) ? 0f : (1f - (float)Resources / (float)MaxResources)) + (float)Resources * Rules.ProvidedValuePerResource;

	public override event EventHandler<EventArgs>? MaxResourcesChanged;

	public PartNetworkResourceInput(PartNetworkResourceInputRules rules)
		: base(rules)
	{
	}

	public override void AddResources(int amount)
	{
		_subnetworkSinks?.PushResources(amount, Rules.Mode, Rand);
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
		if (_subnetworkSinks != null)
		{
			_subnetworkSinks.AvailableCapacityChanged -= OnSinkAvailableCapacityChanged;
			_subnetworkSinks.TotalCapacityChanged -= OnSinkTotalCapacityChanged;
			_subnetworkSinks = null;
		}
	}

	private void OnSubnetworkChanged(object? sender, EventArgs e)
	{
		OnSubnetworkChanged();
	}

	private void OnSubnetworkChanged()
	{
		if (_subnetworkSinks != null)
		{
			_subnetworkSinks.AvailableCapacityChanged -= OnSinkAvailableCapacityChanged;
			_subnetworkSinks.TotalCapacityChanged -= OnSinkTotalCapacityChanged;
		}
		PartSubnetwork<Part, PartComponent> subnet = NetworkNode?.Subnetwork;
		if (subnet != null)
		{
			_subnetworkSinks = subnet.Queries.QueryResourceSinks(new PartNetworkResourceQuery(ResourceType, Rules.NetworkFilter));
			_subnetworkSinks.AvailableCapacityChanged += OnSinkAvailableCapacityChanged;
			_subnetworkSinks.TotalCapacityChanged += OnSinkTotalCapacityChanged;
		}
		OnSinkAvailableCapacityChanged(null, EventArgs.Empty);
		OnSinkTotalCapacityChanged(null, EventArgs.Empty);
	}

	private void OnSinkAvailableCapacityChanged(object? sender, EventArgs e)
	{
		if (!_suppressResourcesChanged)
		{
			OnResourcesChanged();
		}
	}

	private void OnSinkTotalCapacityChanged(object? sender, EventArgs e)
	{
		if (!_suppressResourcesChanged)
		{
			MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
		}
	}
}
