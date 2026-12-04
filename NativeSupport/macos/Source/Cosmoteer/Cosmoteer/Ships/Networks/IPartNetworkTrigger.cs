using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkTrigger : IPartComponentTrigger, IComponentTriggerProvider, IPartNetworkSearchable<IPartNetworkTrigger>, IPartNetworkFilterable
{
	bool IPartNetworkSearchable<IPartNetworkTrigger>.IsValidResult => true;
}
