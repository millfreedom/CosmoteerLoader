using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that is toggled on when a part's health is within a certain range.
/// </summary>
internal class PartHealthToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets the rules for this health toggle.
	/// </summary>
	public new PartHealthToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartHealthToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new PartHealthToggle component.
	/// </summary>
	public PartHealthToggle(PartHealthToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		float healthFraction = (float)Part.Health / (float)Part.Rules.MaxHealth;
		gui.Label($"<white>Health Fraction:</white> {healthFraction}");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		part.HealthChanged += OnPartHealthChanged;
		OnPartHealthChanged(part, part.Health, part.Health, part.SalvageDamage, part.SalvageDamage);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		part.HealthChanged -= OnPartHealthChanged;
	}

	/// <summary>
	/// Called when the attached part's health changes.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		float healthFraction = (float)newHealth / (float)Part.Rules.MaxHealth;
		IsToggleOn = healthFraction >= Rules.MinHealthFraction && healthFraction <= Rules.MaxHealthFraction;
	}
}
