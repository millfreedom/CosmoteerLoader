using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Networks;

namespace Cosmoteer.Ships.Blueprints;

internal class BlueprintPartNetworkRouter : BlueprintPartComponent
{
	private readonly object _routeKey = new object();

	public new PartNetworkRouterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkRouterRules>(base.Rules);
		}
	}

	public BlueprintPartNetworkRouter(PartNetworkRouterRules rules)
		: base(rules)
	{
	}

	protected override void OnPartAttached()
	{
		Ship.BlueprintPartNetworks.RequestRoutesRegistration(Part, Rules.GetAllRoutes(), _routeKey);
	}

	protected override void OnPartDetaching()
	{
		Ship.BlueprintPartNetworks.RequestRoutesDeregistration(Part, _routeKey);
	}
}
