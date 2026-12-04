using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// A part sub-component that is toggled on when the part is buffed.
/// </summary>
internal class PartBuffToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets the rules for this PartBuffToggle component.
	/// </summary>
	public new PartBuffToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartBuffToggleRules>(base.Rules);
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
	/// Creates a new PartBuffToggle component.
	/// </summary>
	public PartBuffToggle(PartBuffToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		if (Part.Buffs != null && Part.Buffs.TryGetValue(Rules.BuffType, out var buffValue))
		{
			gui.Label($"<white>Buff Value:</white> {buffValue:0.0#} ({Rules.BuffType.BuffID})");
		}
		else
		{
			gui.Label($"<white>Buff Value:</white> NOT BUFFED ({Rules.BuffType.BuffID})");
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		part.BuffAdded += OnBuffsUpdated;
		part.BuffUpdated += OnBuffsUpdated;
		part.BuffRemoved += OnBuffsUpdated;
		OnBuffsUpdated(Rules.BuffType, 0f);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		part.BuffAdded -= OnBuffsUpdated;
		part.BuffUpdated -= OnBuffsUpdated;
		part.BuffRemoved -= OnBuffsUpdated;
	}

	/// <summary>
	/// Called when the part's buffs have been updated.
	/// </summary>
	private void OnBuffsUpdated(BuffType? buffType, float v)
	{
		if (buffType == Rules.BuffType)
		{
			bool buffInRange = Part.Buffs != null && Part.Buffs.TryGetValue(Rules.BuffType, out var buffValue) && buffValue >= Rules.MinBuffValue && buffValue <= Rules.MaxBuffValue;
			IsToggleOn = buffInRange != Rules.Invert;
		}
	}
}
