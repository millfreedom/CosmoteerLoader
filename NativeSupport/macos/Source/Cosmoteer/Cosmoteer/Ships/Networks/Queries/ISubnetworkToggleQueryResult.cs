using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkToggleQueryResult : IPartNetworkToggle, IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable
{
	IPartNetworkToggle GetToggleModeHandle(MultiToggleMode mode);
}
