using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal class NetworkRoutesChangedArgs<TPart, TComponent>(List<NetworkRoute<TPart, TComponent>>? created, List<NetworkRoute<TPart, TComponent>>? destroyed) : EventArgs where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly List<NetworkRoute<TPart, TComponent>>? _created = created;

	private readonly List<NetworkRoute<TPart, TComponent>>? _destroyed = destroyed;

	public IEnumerable<NetworkRoute<TPart, TComponent>> Created
	{
		get
		{
			IEnumerable<NetworkRoute<TPart, TComponent>> created = _created;
			return created ?? Enumerable.Empty<NetworkRoute<TPart, TComponent>>();
		}
	}

	public IEnumerable<NetworkRoute<TPart, TComponent>> Destroyed
	{
		get
		{
			IEnumerable<NetworkRoute<TPart, TComponent>> destroyed = _destroyed;
			return destroyed ?? Enumerable.Empty<NetworkRoute<TPart, TComponent>>();
		}
	}
}
