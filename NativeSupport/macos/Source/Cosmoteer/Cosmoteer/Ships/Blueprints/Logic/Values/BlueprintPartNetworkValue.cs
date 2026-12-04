using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartNetworkValue : BaseBlueprintPartNetworkComponent, IPartNetworkValue, IPartComponentValue, IComponentValueProvider, IPartNetworkSearchable<IPartNetworkValue>, IPartNetworkFilterable
{
	private IPartComponentValue? _valueSource;

	public new PartNetworkValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkValueRules>(base.Rules);
		}
	}

	IEnumerable<ID<PartNetworkCategory>>? IPartNetworkFilterable.Categories => Rules.Categories;

	public float Value => _valueSource.Value;

	public event EventHandler<EventArgs>? ValueChanged;

	public BlueprintPartNetworkValue(PartNetworkValueRules rules)
		: base(rules)
	{
	}

	public override void OnNetworkRegistered()
	{
		_valueSource.ValueChanged += OnSourceValueChanged;
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_valueSource = part.GetComponent<IPartComponentValue>(Rules.ValueSource);
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		_valueSource = null;
	}

	protected override void OnNetworkDeregistered2(IShipPartNetworkManager<BlueprintPart, BlueprintPartComponent> network, ComponentNode<BlueprintPart, BlueprintPartComponent> node)
	{
		_valueSource.ValueChanged -= OnSourceValueChanged;
	}

	private void OnSourceValueChanged(object? sender, EventArgs e)
	{
		ValueChanged?.Invoke(this, e);
	}
}
