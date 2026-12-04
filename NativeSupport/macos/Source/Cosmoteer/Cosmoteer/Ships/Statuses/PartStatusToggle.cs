using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Statuses;

internal class PartStatusToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	public new PartStatusToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartStatusToggleRules>(base.Rules);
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

	public PartStatusToggle(PartStatusToggleRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(Part part)
	{
		if (Rules.StatusType.Layer != StatusLayer.Part)
		{
			throw new NotImplementedException();
		}
		part.StatusInfoPopulated += OnStatusesUpdated;
		part.StatusInfoEmptied += OnStatusesUpdated;
		part.StatusInfoValueChanged += OnStatusesUpdated;
		if (part.Statuses != null && part.Statuses.TryGetValue(Rules.StatusType, out IStatusLocationInfo statusInfo))
		{
			OnStatusesUpdated(statusInfo);
		}
		else
		{
			IsToggleOn = Rules.Invert;
		}
	}

	protected override void OnRemovedFromPart(Part part)
	{
		part.StatusInfoPopulated -= OnStatusesUpdated;
		part.StatusInfoEmptied -= OnStatusesUpdated;
		part.StatusInfoValueChanged -= OnStatusesUpdated;
	}

	private void OnStatusesUpdated(object? sender, StatusLocationEventArgs e)
	{
		OnStatusesUpdated(e.LocationInfo);
	}

	private void OnStatusesUpdated(IStatusLocationInfo statusInfo)
	{
		if (statusInfo.StatusType == Rules.StatusType)
		{
			IsToggleOn = IsStatusValueInRange(statusInfo) != Rules.Invert;
		}
	}

	private bool IsStatusValueInRange(IStatusLocationInfo statusInfo)
	{
		if (statusInfo.IsValueValid && Rules.MinStatusValue <= statusInfo.CombinedValue)
		{
			return statusInfo.CombinedValue <= Rules.MaxStatusValue;
		}
		return false;
	}
}
