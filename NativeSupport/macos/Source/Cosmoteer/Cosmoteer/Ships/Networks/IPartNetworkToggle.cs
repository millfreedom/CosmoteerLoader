using System;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkToggle : IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable
{
	int TotalToggles => 1;

	int ToggledOnToggles => IsToggleOn ? 1 : 0;

	bool IPartNetworkSearchable<IPartNetworkToggle>.IsValidResult => true;

	event EventHandler<EventArgs> ToggleCountsChanged
	{
		add
		{
			ToggleChanged += value;
		}
		remove
		{
			ToggleChanged -= value;
		}
	}
}
