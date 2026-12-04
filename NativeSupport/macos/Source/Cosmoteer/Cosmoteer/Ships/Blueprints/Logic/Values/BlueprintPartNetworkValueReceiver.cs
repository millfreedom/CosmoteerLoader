using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartNetworkValueReceiver : BaseBlueprintPartNetworkComponent, IPartComponentValue, IComponentValueProvider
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

	public BlueprintPartNetworkValueReceiver(PartNetworkValueReceiverRules rules)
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
		if (_subnetworkValues != null)
		{
			_subnetworkValues.ValueChanged -= OnSubnetworkValueChanged;
			_subnetworkValues = null;
		}
	}

	protected override void OnPartAttached2()
	{
		if (_subnetworkValues != null)
		{
			_subnetworkValues.ValueChanged += OnSubnetworkValueChanged;
		}
	}

	protected override void OnPartDetaching2()
	{
		if (_subnetworkValues != null)
		{
			_subnetworkValues.ValueChanged -= OnSubnetworkValueChanged;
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
		PartSubnetwork<BlueprintPart, BlueprintPartComponent> subnet = NetworkNode?.Subnetwork;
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
