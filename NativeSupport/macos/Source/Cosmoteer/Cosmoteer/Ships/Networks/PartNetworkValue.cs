using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that exposes an <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" /> to part-networks.
/// </summary>
internal class PartNetworkValue : BasePartNetworkComponent, IPartNetworkValue, IPartComponentValue, IComponentValueProvider, IPartNetworkSearchable<IPartNetworkValue>, IPartNetworkFilterable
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

	public PartNetworkValue(PartNetworkValueRules rules)
		: base(rules)
	{
	}

	public override void OnNetworkRegistered()
	{
		_valueSource.ValueChanged += OnSourceValueChanged;
	}

	protected override void OnAddedToPart2(Part part)
	{
		_valueSource = part.GetComponent<IPartComponentValue>(Rules.ValueSource);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_valueSource = null;
	}

	protected override void OnNetworkDeregistering()
	{
		_valueSource.ValueChanged -= OnSourceValueChanged;
	}

	private void OnSourceValueChanged(object? sender, EventArgs e)
	{
		ValueChanged?.Invoke(this, e);
	}
}
