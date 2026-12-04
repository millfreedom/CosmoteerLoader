namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkQueryCache
{
	ISubnetworkResourceSourceQueryResult QueryResourceSources(PartNetworkResourceQuery query);

	ISubnetworkResourceSinkQueryResult QueryResourceSinks(PartNetworkResourceQuery query);

	ISubnetworkValueQueryResult QueryValues(PartNetworkValueQuery query);

	ISubnetworkToggleQueryResult QueryToggles(PartNetworkToggleQuery query);

	ISubnetworkTriggerQueryResult QueryTriggers(PartNetworkTriggerQuery query);
}
