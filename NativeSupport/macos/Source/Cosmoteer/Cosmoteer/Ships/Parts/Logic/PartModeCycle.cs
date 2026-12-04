using System;
using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that cycles its mode when something is triggered.
/// </summary>
internal class PartModeCycle : PartComponent, IPartComponentMode
{
	private IComponentTriggerProvider? _incrementTrigger;

	private IComponentTriggerProvider? _decrementTrigger;

	/// <summary>
	/// Gets the rules for this PartModeCycle component.
	/// </summary>
	public new PartModeCycleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartModeCycleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current mode of this component.
	/// </summary>
	[Serialize(Optional = true)]
	public int Mode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				ModeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ModeChanged;

	/// <summary>
	/// Creates a new PartModeCycle component.
	/// </summary>
	public PartModeCycle(PartModeCycleRules rules)
		: base(rules)
	{
		Mode = rules.StartingMode ?? rules.ModeRange.Min;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.IncrementTrigger != null)
		{
			_incrementTrigger = Rules.IncrementTrigger.Get(part);
			_incrementTrigger.Triggered += OnIncremented;
		}
		if (Rules.DecrementTrigger != null)
		{
			_decrementTrigger = Rules.DecrementTrigger.Get(part);
			_decrementTrigger.Triggered += OnDecremented;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (_incrementTrigger != null)
		{
			_incrementTrigger.Triggered -= OnIncremented;
			_incrementTrigger = null;
		}
		if (_decrementTrigger != null)
		{
			_decrementTrigger.Triggered -= OnDecremented;
			_decrementTrigger = null;
		}
	}

	/// <summary>
	/// Called when the mode should be incremented.
	/// </summary>
	private void OnIncremented(object? sender, EventArgs e)
	{
		if (Mode < Rules.ModeRange.Max)
		{
			Mode++;
		}
		else if (!Rules.Clamp)
		{
			Mode = Rules.ModeRange.Min;
		}
	}

	/// <summary>
	/// Called when the mode should be decremented.
	/// </summary>
	private void OnDecremented(object? sender, EventArgs e)
	{
		if (Mode > Rules.ModeRange.Min)
		{
			Mode--;
		}
		else if (!Rules.Clamp)
		{
			Mode = Rules.ModeRange.Max;
		}
	}
}
