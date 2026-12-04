using System.Collections.Generic;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal struct PartNetworkSearchResult<T, TPart, TComponent>(List<NetworkRoute<TPart, TComponent>> path, T component) where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	public readonly List<NetworkRoute<TPart, TComponent>> Path = path;

	public readonly T Component = component;
}
