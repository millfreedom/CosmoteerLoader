using System;
using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that switches toggle state when other trigger components fire.
/// </summary>
internal class PartTriggeredToggle : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private IComponentTriggerProvider? _onTrigger;

	private IComponentTriggerProvider? _offTrigger;

	/// <summary>
	/// Gets the rules for this part triggered toggle component.
	/// </summary>
	public new PartTriggeredToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTriggeredToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	[Serialize(Optional = true)]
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
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new PartTriggeredToggle component.
	/// </summary>
	public PartTriggeredToggle(PartTriggeredToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.OnTrigger != null)
		{
			_onTrigger = Rules.OnTrigger.Get(part);
		}
		if (Rules.OffTrigger != null)
		{
			_offTrigger = Rules.OffTrigger.Get(part);
		}
		if (_onTrigger != null && _onTrigger == _offTrigger)
		{
			_onTrigger.Triggered += OnToggleFlipped;
		}
		else
		{
			if (_onTrigger != null)
			{
				_onTrigger.Triggered += OnToggledOn;
			}
			if (_offTrigger != null)
			{
				_offTrigger.Triggered += OnToggledOff;
			}
		}
		IsToggleOn = Rules.StartsOn;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_onTrigger != null && _onTrigger == _offTrigger)
		{
			_onTrigger.Triggered -= OnToggleFlipped;
		}
		else
		{
			if (_onTrigger != null)
			{
				_onTrigger.Triggered -= OnToggledOn;
			}
			if (_offTrigger != null)
			{
				_offTrigger.Triggered -= OnToggledOff;
			}
		}
		_onTrigger = null;
		_offTrigger = null;
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		IsToggleOn = false;
	}

	/// <summary>
	/// Called when the toggle should be flipped.
	/// </summary>
	private void OnToggleFlipped(object? sender, EventArgs e)
	{
		IsToggleOn = !IsToggleOn;
	}

	/// <summary>
	/// Called when the toggle should be turned on.
	/// </summary>
	private void OnToggledOn(object? sender, EventArgs e)
	{
		IsToggleOn = true;
	}

	/// <summary>
	/// Called when the toggle should be turned off.
	/// </summary>
	private void OnToggledOff(object? sender, EventArgs e)
	{
		IsToggleOn = false;
	}
}
