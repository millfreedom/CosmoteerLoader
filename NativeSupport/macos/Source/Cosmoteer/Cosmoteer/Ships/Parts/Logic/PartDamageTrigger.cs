using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that triggers when the part takes damage.
/// </summary>
internal class PartDamageTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	/// <summary>
	/// Gets the rules for this damage trigger.
	/// </summary>
	public new PartDamageTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartDamageTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new damage trigger part component.
	/// </summary>
	public PartDamageTrigger(PartDamageTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		part.HealthChanged += OnPartHealthChanged;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		part.HealthChanged -= OnPartHealthChanged;
	}

	/// <summary>
	/// Called when the attached part's health changes.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		int damage = oldHealth - newHealth;
		if (IsOperational && damage >= Rules.MinDamage.GetValue(Part, 1f) && damage <= Rules.MaxDamage.GetValue(Part, 1f))
		{
			Triggered?.Invoke(this, new TriggerEventArgs(damage));
		}
	}
}
