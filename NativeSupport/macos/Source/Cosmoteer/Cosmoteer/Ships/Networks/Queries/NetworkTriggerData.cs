namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct NetworkTriggerData(IPartNetworkTrigger DataSource) : ISubnetworkQueryDataEntry<IPartNetworkTrigger>;
