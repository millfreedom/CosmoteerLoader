namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct NetworkToggleData(IPartNetworkToggle DataSource, int TotalToggles, int ToggledOnToggles) : ISubnetworkQueryDataEntry<IPartNetworkToggle>;
