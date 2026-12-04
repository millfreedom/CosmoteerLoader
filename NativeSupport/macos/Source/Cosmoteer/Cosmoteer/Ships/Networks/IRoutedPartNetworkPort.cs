using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal interface IRoutedPartNetworkPort<TPart, TComponent> : IPartNetworkPort<TPart, TComponent, IRoutedPartNetworkPort<TPart, TComponent>>, IPartComponent<TPart> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	new IRoutedPartNetworkPortRules Rules { get; }

	IPartNetworkPortRules IPartNetworkPort<TPart, TComponent, IRoutedPartNetworkPort<TPart, TComponent>>.Rules => Rules;

	IPartNetworkNodeProvider<TPart, TComponent>? RouteEndpoint { get; }

	IPartNetworkNodeProvider<TPart, TComponent>? RouteSource { get; }
}
