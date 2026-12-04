using System;
using Cosmoteer.Ships.Parts;
using Halfling.Events;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkNodeProvider<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	ComponentNode<TPart, TComponent>? NetworkNode { get; }

	event EventHandler<ValueChangedEventArgs<ComponentNode<TPart, TComponent>?>> NetworkNodeChanged;
}
