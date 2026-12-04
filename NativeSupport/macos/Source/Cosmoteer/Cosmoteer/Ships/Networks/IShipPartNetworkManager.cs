using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal interface IShipPartNetworkManager<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	Ship Ship { get; }

	IEnumerable<ComponentNode<TPart, TComponent>> ComponentNodes { get; }

	event EventHandler<NetworkChangedArgs<TPart, TComponent>>? NetworkChanged;

	event EventHandler<NetworkRoutesChangedArgs<TPart, TComponent>>? NetworkRoutesChanged;
}
