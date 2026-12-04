using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that combines all values within its part-network that match its criteria.
/// </summary>
internal class PartNetworkValueReceiver : BasePartNetworkComponent, IPartComponentValue, IComponentValueProvider
{
	private ISubnetworkValueQueryResult? _subnetworkValues;

	public new PartNetworkValueReceiverRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkValueReceiverRules>(base.Rules);
		}
	}

	public float Value
	{
		get;
		private set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler<EventArgs>? ValueChanged;

	public PartNetworkValueReceiver(PartNetworkValueReceiverRules rules)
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
		if (_subnetworkValues != null)
		{
			_subnetworkValues.ValueChanged -= OnSubnetworkValueChanged;
			_subnetworkValues = null;
		}
	}

	private void OnSubnetworkChanged(object? _, EventArgs __)
	{
		OnSubnetworkChanged();
	}

	private void OnSubnetworkChanged()
	{
		if (_subnetworkValues != null)
		{
			_subnetworkValues.ValueChanged -= OnSubnetworkValueChanged;
		}
		PartSubnetwork<Part, PartComponent> subnet = NetworkNode?.Subnetwork;
		if (subnet != null)
		{
			_subnetworkValues = subnet.Queries.QueryValues(new PartNetworkValueQuery(Rules.NetworkFilter));
			_subnetworkValues.ValueChanged += OnSubnetworkValueChanged;
		}
		OnSubnetworkValueChanged(null, EventArgs.Empty);
	}

	private void OnSubnetworkValueChanged(object? sender, EventArgs e)
	{
		Value = Rules.Mode switch
		{
			MultiValueMode.Add => _subnetworkValues.TotalValue, 
			MultiValueMode.Multiply => _Multiply(), 
			MultiValueMode.Min => _Min(), 
			MultiValueMode.Max => _Max(), 
			MultiValueMode.Average => _subnetworkValues.TotalValue / (float)_subnetworkValues.ValueCount, 
			_ => throw new InvalidEnumArgumentException("Mode"), 
		};
		float _Max()
		{
			float combinedValue = float.NegativeInfinity;
			foreach (float value in _subnetworkValues.Values)
			{
				combinedValue = Mathx.Max(combinedValue, value);
			}
			return combinedValue;
		}
		float _Min()
		{
			float combinedValue = float.PositiveInfinity;
			foreach (float value in _subnetworkValues.Values)
			{
				combinedValue = Mathx.Min(combinedValue, value);
			}
			return combinedValue;
		}
		float _Multiply()
		{
			float combinedValue = 1f;
			foreach (float value in _subnetworkValues.Values)
			{
				combinedValue *= value;
			}
			return combinedValue;
		}
	}
}
