using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that exposes an <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> to part-networks.
/// </summary>
internal class PartNetworkToggle : BasePartNetworkComponent, IPartNetworkToggle, IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable
{
	private IPartComponentToggle? _toggleSource;

	public new PartNetworkToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkToggleRules>(base.Rules);
		}
	}

	IEnumerable<ID<PartNetworkCategory>>? IPartNetworkFilterable.Categories => Rules.Categories;

	public bool IsToggleOn => _toggleSource.IsToggleOn;

	public bool IsToggleOnAnticipated => _toggleSource.IsToggleOnAnticipated;

	public event EventHandler<EventArgs>? ToggleChanged;

	public PartNetworkToggle(PartNetworkToggleRules rules)
		: base(rules)
	{
	}

	public override void OnNetworkRegistered()
	{
		_toggleSource.ToggleChanged += OnSourceToggleChanged;
	}

	protected override void OnAddedToPart2(Part part)
	{
		_toggleSource = part.GetComponent<IPartComponentToggle>(Rules.ToggleSource);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_toggleSource = null;
	}

	protected override void OnNetworkDeregistering()
	{
		_toggleSource.ToggleChanged -= OnSourceToggleChanged;
	}

	private void OnSourceToggleChanged(object? sender, EventArgs e)
	{
		ToggleChanged?.Invoke(this, e);
	}
}
