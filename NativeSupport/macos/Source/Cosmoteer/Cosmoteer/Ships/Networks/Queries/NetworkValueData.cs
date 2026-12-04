namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct NetworkValueData(IPartNetworkValue DataSource, float Value) : ISubnetworkQueryDataEntry<IPartNetworkValue>;
