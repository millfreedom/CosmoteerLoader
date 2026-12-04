using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that provides network routes between other part-network components on its attached part.
/// </summary>
internal class PartNetworkRouter : OperationalPartComponent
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

	public PartNetworkRouter(PartNetworkRouterRules rules)
		: base(rules)
	{
	}

	protected override void OnOperational()
	{
		Ship.PartNetworks.RequestRoutesRegistration(Part, Rules.GetAllRoutes(), _routeKey);
	}

	protected override void OnNonOperational()
	{
		Ship.PartNetworks.RequestRoutesDeregistration(Part, _routeKey);
	}
}
