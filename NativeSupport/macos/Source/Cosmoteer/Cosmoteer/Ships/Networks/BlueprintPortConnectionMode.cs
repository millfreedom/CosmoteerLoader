namespace Cosmoteer.Ships.Networks;

public enum BlueprintPortConnectionMode
{
	/// <summary>
	/// Blueprint ports will connect as long as their rules each contain one of a non-null
	/// <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.RouteSource" /> and <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.RouteEndpoint" /> pair.
	/// A <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.BlueprintRouteSource" /> and <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.BlueprintRouteEndpoint" /> pair is also valid.
	/// </summary>
	Hypothetical,
	/// <summary>
	/// Blueprint ports will only connect if they can form at least one valid route from a
	/// <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.BlueprintRouteSource" /> component to a <see cref="P:Cosmoteer.Ships.Networks.BasePartNetworkPortRules.BlueprintRouteEndpoint" /> component.
	/// </summary>
	RequireRoutes,
	/// <summary>
	/// Blueprint ports will connect regardless of whether a route can be formed.
	/// </summary>
	Always
}
