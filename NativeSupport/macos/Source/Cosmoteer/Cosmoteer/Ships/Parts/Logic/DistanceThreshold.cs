using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that toggles on and off and provides a value depending on the distance provided by another component relative to a set distance.
/// </summary>
internal class DistanceThreshold : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentValue, IComponentValueProvider
{
	private IPartComponentDistance? _distanceFrom;

	/// <summary>
	/// Gets the rules for this DistanceThreshold component.
	/// </summary>
	public new DistanceThresholdRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<DistanceThresholdRules>(base.Rules);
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
	/// Gets the current value.
	/// </summary>
	public float Value
	{
		get;
		private set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new DistanceThreshold component.
	/// </summary>
	public DistanceThreshold(DistanceThresholdRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		gui.Label($"<white>Distance:</white> {_distanceFrom.Distance:0.0#}");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_distanceFrom = part.GetComponent<IPartComponentDistance>(Rules.GetDistanceFrom);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_distanceFrom = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Ship.Parts.RegisterFixedUpdateCallback(22, OnCheckDistanceThreshold);
		OnCheckDistanceThreshold(null, null);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(22, OnCheckDistanceThreshold);
		IsToggleOn = false;
	}

	/// <summary>
	/// Called every frame while operational to update the toggle state of this DistanceThreshold.
	/// </summary>
	private void OnCheckDistanceThreshold(FixedUpdater? fixedUpdater, SceneRoot? root)
	{
		float threshold;
		if (Rules.UseCommandDistance && Ship.Commands.CurConfirmedCommand is BaseFollowCommand bfc && _distanceFrom.TryGetShipToShipDistance(bfc.Target, out var distance))
		{
			threshold = bfc.FollowRadius.GetValueOrDefault();
		}
		else
		{
			threshold = Rules.ThresholdDistance.GetValue(Part, 1f);
			distance = _distanceFrom.Distance;
		}
		bool on = distance >= threshold;
		IsToggleOn = on != Rules.InvertToggle;
		float delta = Mathx.Abs(distance - threshold);
		float value = Mathx.Pow(Mathx.InverseLerp(0f, Rules.ValueFalloffFromThreshold, delta), Rules.ValueFalloffFromThresholdExponent);
		Value = (Rules.InvertValue ? value : (1f - value));
	}
}
