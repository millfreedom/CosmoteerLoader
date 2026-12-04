using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that exposes an <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentTrigger" /> to part-networks.
/// </summary>
internal class PartNetworkTrigger : BasePartNetworkComponent, IPartNetworkTrigger, IPartComponentTrigger, IComponentTriggerProvider, IPartNetworkSearchable<IPartNetworkTrigger>, IPartNetworkFilterable
{
	private IComponentTriggerProvider? _triggerSource;

	public new PartNetworkTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkTriggerRules>(base.Rules);
		}
	}

	IEnumerable<ID<PartNetworkCategory>>? IPartNetworkFilterable.Categories => Rules.Categories;

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartNetworkTrigger(PartNetworkTriggerRules rules)
		: base(rules)
	{
	}

	public override void OnNetworkRegistered()
	{
		_triggerSource.Triggered += OnSourceTriggered;
	}

	protected override void OnAddedToPart2(Part part)
	{
		_triggerSource = Rules.TriggerSource.Get(part);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_triggerSource = null;
	}

	protected override void OnNetworkDeregistering()
	{
		_triggerSource.Triggered -= OnSourceTriggered;
	}

	private void OnSourceTriggered(object? sender, TriggerEventArgs e)
	{
		Triggered?.Invoke(this, e);
	}
}
