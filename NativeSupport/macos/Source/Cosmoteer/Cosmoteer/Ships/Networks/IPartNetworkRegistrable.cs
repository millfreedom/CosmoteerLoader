using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Provides callbacks for part-network component registration events. 
/// </summary>
internal interface IPartNetworkRegistrable<TPart, TComponent> : IPartNetworkNodeProvider<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	/// <summary>
	/// Invoked during the registration process for the component, after its <see cref="T:Cosmoteer.Ships.Networks.ComponentNode`2" /> has been created.
	/// </summary>
	void OnNetworkRegistering(ComponentNode<TPart, TComponent> node);

	/// <summary>
	/// Invoked on completion of registration for the component.
	/// </summary>
	void OnNetworkRegistered();

	/// <summary>
	/// Invoked on completion of deregistration for the component.
	/// </summary>
	void OnNetworkDeregistered(IShipPartNetworkManager<TPart, TComponent> network, PartSubnetwork<TPart, TComponent>? subnetwork);
}
