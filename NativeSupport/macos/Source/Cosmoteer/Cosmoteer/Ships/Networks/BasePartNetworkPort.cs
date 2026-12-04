using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// The base class for 'port' part components that allow for part-network routing between different parts.
/// </summary>
internal abstract class BasePartNetworkPort : OperationalPartComponent, IRoutedPartNetworkPort<Part, PartComponent>, IPartNetworkPort<Part, PartComponent, IRoutedPartNetworkPort<Part, PartComponent>>, IPartComponent<Part>
{
	public new BasePartNetworkPortRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartNetworkPortRules>(base.Rules);
		}
	}

	IRoutedPartNetworkPortRules IRoutedPartNetworkPort<Part, PartComponent>.Rules => Rules;

	public IPartNetworkNodeProvider<Part, PartComponent>? RouteEndpoint { get; private set; }

	public IPartNetworkNodeProvider<Part, PartComponent>? RouteSource { get; private set; }

	protected BasePartNetworkPort(BasePartNetworkPortRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Outputs the ship-relative rects that this port is considered to occupy, and the rects that this port should search for other port receiver areas within.
	/// </summary>
	public abstract IEnumerable<PortRectPair> GetPortRects();

	/// <summary>
	/// Returns whether the port is able to support a new connection.
	/// </summary>
	public abstract bool CanSupportNewConnection(bool blueprintPartsOnly);

	/// <summary>
	/// Returns whether the port 'agrees' to a connection with another <see cref="T:Cosmoteer.Ships.Networks.BasePartNetworkPort" />.
	/// </summary>
	public abstract bool ShouldConnect(IntRect receiverArea, IRoutedPartNetworkPort<Part, PartComponent> otherPort, IntRect otherReceiverArea);

	/// <summary>
	/// Connects this port to another port and its node. Called in tandem on <paramref name="otherPort" />.
	/// </summary>
	public abstract void Connect(IRoutedPartNetworkPort<Part, PartComponent> otherPort, IntRect receiverArea, IntRect otherReceiverArea);

	/// <summary>
	/// Handles a disconnection from a previously connected port.
	/// </summary>
	public abstract void OnDisconnect(IRoutedPartNetworkPort<Part, PartComponent> otherPort);

	public abstract void OnDeregistering(Ship ship);

	protected override void OnAddedToPart2(Part part)
	{
		ID<PartComponentRules>? routeEndpoint = Rules.RouteEndpoint;
		if (routeEndpoint.HasValue)
		{
			ID<PartComponentRules> endpointID = routeEndpoint.GetValueOrDefault();
			RouteEndpoint = Part.GetComponent<IPartNetworkNodeProvider<Part, PartComponent>>(endpointID);
		}
		routeEndpoint = Rules.RouteSource;
		if (routeEndpoint.HasValue)
		{
			ID<PartComponentRules> routeSourceID = routeEndpoint.GetValueOrDefault();
			RouteSource = Part.GetComponent<IPartNetworkNodeProvider<Part, PartComponent>>(routeSourceID);
		}
	}

	protected override void OnOperational()
	{
		Ship.PartNetworks.RequestPortRegistration(this);
	}

	protected override void OnNonOperational()
	{
		Ship.PartNetworks.BeginBatchOperation();
		Ship.PartNetworks.RequestPortDeregistration(this);
		Ship.PartNetworks.EndBatchOperation();
	}
}
