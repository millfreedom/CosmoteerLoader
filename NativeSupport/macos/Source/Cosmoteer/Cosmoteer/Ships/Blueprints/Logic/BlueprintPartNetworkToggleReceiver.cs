using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic;

internal class BlueprintPartNetworkToggleReceiver : BaseBlueprintPartNetworkComponent, IPartComponentToggle, IComponentToggleProvider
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

	public BlueprintPartNetworkToggleReceiver(PartNetworkToggleReceiverRules rules)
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

	protected override void OnNetworkDeregistered2(IShipPartNetworkManager<BlueprintPart, BlueprintPartComponent> network, ComponentNode<BlueprintPart, BlueprintPartComponent> node)
	{
		node.SubnetworkChanged -= OnSubnetworkChanged;
		if (_subnetworkToggles != null)
		{
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged -= OnSubnetworkToggleChanged;
			_subnetworkToggles = null;
		}
	}

	protected override void OnPartAttached2()
	{
		if (_subnetworkToggles != null)
		{
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged += OnSubnetworkToggleChanged;
		}
	}

	protected override void OnPartDetaching2()
	{
		if (_subnetworkToggles != null)
		{
			_subnetworkToggles.GetToggleModeHandle(Rules.Mode).ToggleChanged -= OnSubnetworkToggleChanged;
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
		PartSubnetwork<BlueprintPart, BlueprintPartComponent> subnet = NetworkNode?.Subnetwork;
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
