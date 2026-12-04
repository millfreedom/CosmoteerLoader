namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct NetworkResourceSourceData(IPartNetworkResourceSource DataSource, int AvailableResources, int MaxResources) : ISubnetworkQueryDataEntry<IPartNetworkResourceSource>;
