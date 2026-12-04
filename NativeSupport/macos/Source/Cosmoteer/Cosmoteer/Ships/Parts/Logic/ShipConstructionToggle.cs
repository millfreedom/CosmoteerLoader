using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that exposes a toggle state based on whether the ship has <see cref="T:Cosmoteer.Ships.Construction.ConstructionManager" /> operations queued.
/// </summary>
internal class ShipConstructionToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	public new ShipConstructionToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ShipConstructionToggleRules>(base.Rules);
		}
	}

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

	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	public event EventHandler<EventArgs>? ToggleChanged;

	public ShipConstructionToggle(ShipConstructionToggleRules rules)
		: base(rules)
	{
	}

	protected override void OnPartAttached()
	{
		if (Ship.OptionalConstructionManager != null)
		{
			SubscribeToConstructionEvents();
		}
		else
		{
			Ship.ConstructionManagerCreated += OnConstructionManagerCreated;
		}
	}

	private void OnConstructionManagerCreated(object? _, EventArgs __)
	{
		Ship.ConstructionManagerCreated -= OnConstructionManagerCreated;
		SubscribeToConstructionEvents();
	}

	private void SubscribeToConstructionEvents()
	{
		Ship.ConstructionManager.AnyConstructionChanged += OnConstructionChanged;
		OnConstructionChanged(null, EventArgs.Empty);
	}

	protected override void OnPartDetaching()
	{
		Ship.ConstructionManager.AnyConstructionChanged -= OnConstructionChanged;
	}

	private void OnConstructionChanged(object? sender, EventArgs e)
	{
		IsToggleOn = (Rules.IgnoreRepairs ? Ship.ConstructionManager.HasAnyNonRepairsQueued : Ship.ConstructionManager.HasAnyQueued);
	}
}
