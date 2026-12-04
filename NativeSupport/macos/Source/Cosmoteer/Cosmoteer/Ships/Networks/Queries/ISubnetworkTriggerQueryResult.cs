using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkTriggerQueryResult : IPartNetworkTrigger, IPartComponentTrigger, IComponentTriggerProvider, IPartNetworkSearchable<IPartNetworkTrigger>, IPartNetworkFilterable
{
}
