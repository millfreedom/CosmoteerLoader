using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

internal class NetworkChangedArgs<TPart, TComponent> : EventArgs where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly List<ComponentNode<TPart, TComponent>>? _addedComponents;

	private readonly List<ComponentNode<TPart, TComponent>>? _removedComponents;

	private readonly List<NetworkRoute<TPart, TComponent>>? _createdRoutes;

	private readonly List<NetworkRoute<TPart, TComponent>>? _destroyedRoutes;

	public IEnumerable<ComponentNode<TPart, TComponent>> AddedComponents
	{
		get
		{
			IEnumerable<ComponentNode<TPart, TComponent>> addedComponents = _addedComponents;
			return addedComponents ?? Enumerable.Empty<ComponentNode<TPart, TComponent>>();
		}
	}

	public IEnumerable<ComponentNode<TPart, TComponent>> RemovedComponents
	{
		get
		{
			IEnumerable<ComponentNode<TPart, TComponent>> removedComponents = _removedComponents;
			return removedComponents ?? Enumerable.Empty<ComponentNode<TPart, TComponent>>();
		}
	}

	public IEnumerable<NetworkRoute<TPart, TComponent>> CreatedRoutes
	{
		get
		{
			IEnumerable<NetworkRoute<TPart, TComponent>> createdRoutes = _createdRoutes;
			return createdRoutes ?? Enumerable.Empty<NetworkRoute<TPart, TComponent>>();
		}
	}

	public IEnumerable<NetworkRoute<TPart, TComponent>> DestroyedRoutes
	{
		get
		{
			IEnumerable<NetworkRoute<TPart, TComponent>> destroyedRoutes = _destroyedRoutes;
			return destroyedRoutes ?? Enumerable.Empty<NetworkRoute<TPart, TComponent>>();
		}
	}

	public NetworkChangedArgs(List<ComponentNode<TPart, TComponent>>? addedComponents, List<ComponentNode<TPart, TComponent>>? removedComponents, List<NetworkRoute<TPart, TComponent>>? createdRoutes, List<NetworkRoute<TPart, TComponent>>? destroyedRoutes)
	{
		_addedComponents = addedComponents;
		_removedComponents = removedComponents;
		_createdRoutes = createdRoutes;
		_destroyedRoutes = destroyedRoutes;
	}
}
