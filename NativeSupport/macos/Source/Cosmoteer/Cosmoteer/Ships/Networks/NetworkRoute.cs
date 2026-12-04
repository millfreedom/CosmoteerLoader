using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Defines an active, directed connection between two <see cref="T:Cosmoteer.Ships.Networks.ComponentNode`2" />.
/// </summary>
internal class NetworkRoute<TPart, TComponent>(ComponentNode<TPart, TComponent> origin, ComponentNode<TPart, TComponent> endpoint, object? key) where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	/// <summary>
	/// The source node.
	/// </summary>
	public readonly ComponentNode<TPart, TComponent> Origin = origin;

	/// <summary>
	/// The destination node.
	/// </summary>
	public readonly ComponentNode<TPart, TComponent> Endpoint = endpoint;

	/// <summary>
	/// The object that the route is keyed to, if any.
	/// </summary>
	public readonly object? Key = key;
}
