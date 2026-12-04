using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that combines multiple other trigger components into a single trigger component.
/// </summary>
internal class PartMultiTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private readonly IComponentTriggerProvider?[]? _triggers;

	private readonly BuffMultiProxyHandler<IComponentTriggerProvider>? _viaBuffs;

	/// <summary>
	/// Gets the rules for this part multi trigger component.
	/// </summary>
	public new PartMultiTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartMultiTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new part multi trigger component.
	/// </summary>
	public PartMultiTrigger(PartMultiTriggerRules rules)
		: base(rules)
	{
		if (rules.Triggers != null)
		{
			_triggers = new IComponentTriggerProvider[rules.Triggers.Length];
		}
		if (Rules.ViaBuffs != null)
		{
			_viaBuffs = new BuffMultiProxyHandler<IComponentTriggerProvider>(Rules.ViaBuffs, OnViaBuffTriggerAdded, OnViaBuffTriggerRemoved);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.Triggers != null)
		{
			for (int i = 0; i < Rules.Triggers.Length; i++)
			{
				ref IComponentTriggerProvider trigger = ref _triggers[i];
				trigger = Rules.Triggers[i].Get(part);
				trigger.Triggered += OnTriggered;
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_triggers != null)
		{
			for (int i = 0; i < _triggers.Length; i++)
			{
				ref IComponentTriggerProvider trigger = ref _triggers[i];
				trigger.Triggered -= OnTriggered;
				trigger = null;
			}
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		_viaBuffs?.OnPartAttached(Part);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		_viaBuffs?.OnPartDetaching(Part);
	}

	/// <summary>
	/// Called when one of the triggers has been triggered.
	/// </summary>
	private void OnTriggered(object? sender, TriggerEventArgs e)
	{
		if (IsOperational)
		{
			Triggered?.Invoke(this, e);
		}
	}

	/// <summary>
	/// Called when a trigger is added via the buff system.
	/// </summary>
	private void OnViaBuffTriggerAdded(IComponentTriggerProvider trigger)
	{
		trigger.Triggered += OnTriggered;
	}

	/// <summary>
	/// Called when a trigger is removed via the buff system.
	/// </summary>
	private void OnViaBuffTriggerRemoved(IComponentTriggerProvider trigger)
	{
		trigger.Triggered -= OnTriggered;
	}
}
