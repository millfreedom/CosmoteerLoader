using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that combines all toggles within its part-network that match a criteria.
/// </summary>
internal class PartNetworkToggleReceiver : BasePartNetworkComponent, IPartComponentToggle, IComponentToggleProvider
{
	private ISubnetworkToggleQueryResult? _subnetworkToggles;

	public new PartNetworkToggleReceiverRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkToggleReceiverRules>(base.Rules);
		}
	}

	public bool IsToggleOn
	{
		get;
		private set
		{
			if (!value.Equals(field))
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public bool IsToggleOnAnticipated => (_subnetworkToggles?.GetToggleModeHandle(Rules.Mode).IsToggleOnAnticipated ?? false) != Rules.Invert;

	public event EventHandler<EventArgs>? ToggleChanged;

	public PartNetworkToggleReceiver(PartNetworkToggleReceiverRules rules)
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
		if (_subnetworkToggles != null)
		{
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged -= OnSubnetworkToggleChanged;
			_subnetworkToggles = null;
		}
	}

	private void OnSubnetworkChanged(object? _, EventArgs __)
	{
		OnSubnetworkChanged();
	}

	private void OnSubnetworkChanged()
	{
		if (_subnetworkToggles != null)
		{
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged -= OnSubnetworkToggleChanged;
		}
		PartSubnetwork<Part, PartComponent> subnet = NetworkNode?.Subnetwork;
		if (subnet != null)
		{
			_subnetworkToggles = subnet.Queries.QueryToggles(new PartNetworkToggleQuery(Rules.NetworkFilter));
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged += OnSubnetworkToggleChanged;
		}
		OnSubnetworkToggleChanged(null, EventArgs.Empty);
	}

	private void OnSubnetworkToggleChanged(object? sender, EventArgs e)
	{
		IsToggleOn = _subnetworkToggles.GetToggleModeHandle(Rules.Mode).IsToggleOn;
	}
}
