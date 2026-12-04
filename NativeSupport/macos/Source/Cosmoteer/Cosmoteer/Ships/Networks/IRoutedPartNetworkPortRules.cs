using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal interface IRoutedPartNetworkPortRules : IPartNetworkPortRules
{
	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that inbound routes should connect to. If null, inbound routes will not be created.
	/// </summary>
	ID<PartComponentRules>? RouteEndpoint { get; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that outbound routes should connect from. If null, outbound routes will not be created.
	/// </summary>
	ID<PartComponentRules>? RouteSource { get; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that inbound blueprint routes should connect to.
	/// If null, inbound blueprint routes will not be created.
	/// </summary>
	ID<PartComponentRules>? BlueprintRouteEndpoint { get; }

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component ID that outbound blueprint routes should connect from.
	/// If null, outbound blueprint routes will not be created.
	/// </summary>
	ID<PartComponentRules>? BlueprintRouteSource { get; }
}
