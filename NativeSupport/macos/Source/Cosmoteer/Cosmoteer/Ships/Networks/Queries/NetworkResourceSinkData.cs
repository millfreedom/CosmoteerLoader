namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct NetworkResourceSinkData(IPartNetworkResourceSink DataSource, int AvailableCapacity, int TotalCapacity) : ISubnetworkQueryDataEntry<IPartNetworkResourceSink>;
